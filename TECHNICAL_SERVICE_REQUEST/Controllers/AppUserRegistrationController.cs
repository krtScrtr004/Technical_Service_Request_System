using Serilog;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using TECHNICAL_SERVICE_REQUEST.Attributes;
using TECHNICAL_SERVICE_REQUEST.Core;
using TECHNICAL_SERVICE_REQUEST.Enumerables;
using TECHNICAL_SERVICE_REQUEST.Models;
using TECHNICAL_SERVICE_REQUEST.Services;
using TECHNICAL_SERVICE_REQUEST.Utilities;

namespace TECHNICAL_SERVICE_REQUEST.Controllers
{
    [RoutePrefix("Registration")]
    public class AppUserRegistrationController : BaseController
    {
        [Route("Index")]
        [Authorize2]
        [AuthenticateUserPrivilege(new int[] { AppUserRoleEnum.ADMIN })]
        public ActionResult Index()
        {
            var currentUser = GetAppUserSession();
            if (currentUser == null)
            {
                throw new HttpException(403, "Forbidden");
            }

            try
            {
                ViewBag.CurrentUser = currentUser;
                return View();
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"An error occured while loading account registrations list page: {ex.Message}");
                return RedirectToAction("Error", "Home");
            }

        }

        [Route("Create")]
        [AllowAnonymous]
        public ActionResult Create()
        {
            try
            {
                return View(new AppUserRegistrationCreateViewModel());
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"An error occured while loading account registration create page: {ex.Message}");
                return RedirectToAction("Error", "Home");
            }
        }

        [Route("Create")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public ActionResult Create(AppUserRegistrationCreateViewModel appUserRegistrationCreateViewModel)
        {
            if (!ModelState.IsValid)
            {
                var errors = GetModelStateErrors();
                Log.Warning($"Model state is invalid: {errors}");
                return View(appUserRegistrationCreateViewModel);
            }

            using (var transaction = _db.Database.BeginTransaction())
            {
                try
                {
                    var isEmailTakenR = _db.AppUserRegistrations
                        .Count(i => i.Email == appUserRegistrationCreateViewModel.Email);
                    var isEmailTakenU = _db.AppUsers
                        .Count(i => i.Email == appUserRegistrationCreateViewModel.Email);
                    if (isEmailTakenR > 0 || isEmailTakenU > 0)
                    {
                        TempData["alertModal"] = new AlertModalUtility()
                        {
                            Title = "Error",
                            Message = "Email has already been taken.",
                            Status = AlertModalStatus.Error
                        };
                        return View();
                    }

                    var registration = new AppUserRegistration
                    {
                        ContactNumber = appUserRegistrationCreateViewModel.ContactNumber,
                        Email = appUserRegistrationCreateViewModel.Email,
                        FirstName = appUserRegistrationCreateViewModel.FirstName.Trim().ToUpper(),
                        LastName = appUserRegistrationCreateViewModel.LastName.Trim().ToUpper(),
                        MiddleName = appUserRegistrationCreateViewModel.MiddleName?.Trim().ToUpper(),
                        ExtensionName = appUserRegistrationCreateViewModel.ExtensionName?.Trim().ToUpper(),
                        Office = appUserRegistrationCreateViewModel.Office?.Trim().ToUpper(),
                        Position = appUserRegistrationCreateViewModel.Position?.Trim().ToUpper(),
                        RequestDate = DateTime.Now
                    };
                    _db.AppUserRegistrations.Add(registration);
                    _db.SaveChanges();

                    transaction.Commit();

                    // Refresh the registration list for all admin clients
                    var notificationService = new NotificationService();
                    notificationService.NotifyAdminNewRegistrationRequest();

                    var encryptedId = Custom.Controllers.EncryptionHelper.Encrypt(registration.Id.ToString());

                    Log.Information($"New registration request created with ID {registration.Id} and email {registration.Email}");
                    return RedirectToAction(
                        "Success",
                        "Registration",
                        new { userId = encryptedId }
                    );
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["alertModal"] = new AlertModalUtility()
                    {
                        Title = "Error",
                        Message = "An error occurred while making a request. Please try again.",
                        Status = AlertModalStatus.Error
                    };
                    Log.Error(ex, $"An error occurred while creating a registration request for email {appUserRegistrationCreateViewModel.Email}");
                    ModelState.AddModelError("", "An error occurred while making a request: " + ex.Message);
                    return View(appUserRegistrationCreateViewModel);
                }
            }
        }

        [Route("Success")]
        [AllowAnonymous]
        public ActionResult Success(string userId)
        {
            // Decrypt the id
            try
            {
                var dec = Custom.Controllers.EncryptionHelper.Decrypt(userId);
                int? id = Int32.Parse(dec);
                if (!id.HasValue)
                {
                    throw new HttpException(403, "Forbidden");
                }

                // Find the registration request by the decrypted id
                var registration = _db.AppUserRegistrations
                    .FirstOrDefault(i => i.Id == id);
                if (registration == null)
                {
                    throw new HttpException(404, "Not found");
                }

                return View(new AppUserRegistrationVerifyAccountModel
                {
                    Registration = registration
                });
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"An error occured while loading account creation success page: {ex.Message}");
                return RedirectToAction("NotFound", "Error");
            }
        }

        #region API

        [Route("GetRegistrationRequests/")]
        [Authorize2]
        [AuthenticateUserPrivilege(new int[] { AppUserRoleEnum.ADMIN })]
        public ActionResult GetRegistrationRequests()
        {
            try
            {
                // Authenticate user
                int.TryParse(Request["userId"], out int Id);
                var associatedUser = _db.AppUsers
                    .Where(i => i.Id == Id)
                    .Select(i => new
                    {
                        i.Id,
                        i.RoleId,
                        i.ContactNumber,
                        i.IsActive,
                    })
                    .FirstOrDefault();
                if (associatedUser == null || associatedUser?.IsActive == false)
                {
                    throw new Exception("User not found.");
                }

                if (associatedUser.RoleId != (int)AppUserRoleEnum.ADMIN)
                {
                    throw new Exception("You do not have permission to access this resource.");
                }

                // Get DataTables parameters from request
                var draw = Request["draw"];
                var start = Request["start"];
                var length = Request["length"];
                var searchValue = Request["search[value]"];
                var sortColumn = Request["order[0][column]"];
                var sortDirection = Request["order[0][dir]"];

                int[] statusFilters = string.IsNullOrEmpty(Request["statusFilter"])
                    ? Request["statusFilter"]
                        .Split(',')
                        .Select(int.Parse)
                        .ToArray()
                    : new int[] {};
                var requestDateFilters = string.IsNullOrEmpty(Request["requestDateFilter"])
                    ? Request["requestDateFilter"]
                        .Split(',')
                        .Select(int.Parse)
                        .ToArray()
                    : new int[] { }; ;

                var query = _db.AppUserRegistrations.AsQueryable();

                // Filter by status
                if (statusFilters.Length > 0 && statusFilters[0] > 0)
                {
                    query = this.ApplyStatusFilter(query, statusFilters);
                }

                // Filter by request date
                if (requestDateFilters.Length > 0 && requestDateFilters[0] > 0)
                {
                    query = this.ApplyRequestDateFilter(query, requestDateFilters);
                }

                var recordsTotal = query.Count();

                // Apply search filter
                if (!string.IsNullOrEmpty(searchValue))
                {
                    query = query.Where(i =>
                        i.FirstName.Contains(searchValue) ||
                        i.MiddleName.Contains(searchValue) ||
                        i.LastName.Contains(searchValue) ||
                        i.Email.Contains(searchValue)
                    );
                }
                var recordsFiltered = query.Count();

                // Apply sorting
                if (!string.IsNullOrEmpty(sortColumn) && !string.IsNullOrEmpty(sortDirection))
                {
                    int columnIndex = int.Parse(sortColumn);
                    switch (columnIndex)
                    {
                        case 1:
                            query = sortDirection == "asc"
                                ? query.OrderBy(i => i.LastName)
                                : query.OrderByDescending(i => i.LastName);
                            break;
                        case 2:
                            query = sortDirection == "asc"
                                ? query.OrderBy(i => i.Email)
                                : query.OrderByDescending(i => i.Email);
                            break;
                        case 3:
                            query = sortDirection == "asc"
                                ? query.OrderBy(i => i.RequestDate)
                                : query.OrderByDescending(i => i.RequestDate);
                            break;
                        default:
                            query = query.OrderByDescending(i => i.RequestDate); // Default sorting
                            break;
                    }
                }
                else
                {
                    query = query.OrderByDescending(i => i.RequestDate); // Default sorting
                }

                var data = query
                    .Skip(int.Parse(start))
                    .Take(int.Parse(length))
                    .ToList()
                    .Select(i => new
                    {
                        i.Id,
                        i.FirstName,
                        i.MiddleName,
                        i.LastName,
                        i.Email,
                        i.IsApproved,
                        i.IsDenied,
                        RequestDate = i.RequestDate.HasValue
                            ? i.RequestDate.Value.ToString("yyyy-MM-ddTHH:mm:ss")
                            : null
                    })
                    .ToList();

                return Json(new
                {
                    draw,
                    recordsTotal,
                    recordsFiltered,
                    data
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"An error occurred while fetching registration requests for user ID {GetAppUserSession()?.Id.ToString() ?? "Unknown"}");
                return Json(
                    new { success = false, message = ex.Message },
                    JsonRequestBehavior.AllowGet
                );
            }
        }

        private IQueryable<AppUserRegistration> ApplyStatusFilter(IQueryable<AppUserRegistration> query, int[] statuses)
        {
            if (statuses == null || statuses.Length == 0)
            {
                return query;
            }

            var includePending = statuses.Contains(1);
            var includeApproved = statuses.Contains(2);
            var includeDeclined = statuses.Contains(3);

            // Build OR predicate so any selected status is included
            query = query.Where(i =>
                (includePending && !i.IsApproved && !i.IsDenied) ||
                (includeApproved && i.IsApproved) ||
                (includeDeclined && i.IsDenied)
            );

            return query;
        }

        private IQueryable<AppUserRegistration> ApplyRequestDateFilter(IQueryable<AppUserRegistration> query, int[] requestDates)
        {
            if (requestDates == null || requestDates.Length == 0)
            {
                return query;
            }

            var now = DateTime.Now;
            var today = now.Date;

            var weekStart = GeneralUtilities.GetStartOfWeek(today, DayOfWeek.Monday); // or Sunday
            var nextWeekStart = weekStart.AddDays(7);

            var includeToday = requestDates.Contains(1);
            var includeWeek = requestDates.Contains(2);
            var includeMonth = requestDates.Contains(3);
            var includeYear = requestDates.Contains(4);

            query = query.Where(q =>
                (includeToday && (q.RequestDate.HasValue && DbFunctions.TruncateTime(q.RequestDate.Value) == DbFunctions.TruncateTime(today))) ||
                (includeWeek && (q.RequestDate.HasValue && q.RequestDate.Value >= weekStart && q.RequestDate.Value < nextWeekStart)) ||
                (includeMonth && (q.RequestDate.HasValue && q.RequestDate.Value.Year == now.Year && q.RequestDate.Value.Month == now.Month)) ||
                (includeYear && (q.RequestDate.HasValue && q.RequestDate.Value.Year == now.Year))
            );

            return query;
        }

        private IQueryable<AppUserRegistration> ApplySorting(IQueryable<AppUserRegistration> query, int sortColumn, string sortDirection)
        {
            int columnIndex = int.Parse(sortColumn);
            switch (columnIndex)
            {
                case 1:
                    query = sortDirection == "asc"
                        ? query.OrderBy(i => i.LastName)
                        : query.OrderByDescending(i => i.LastName);
                case 2:
                    query = sortDirection == "asc"
                        ? query.OrderBy(i => i.Email)
                        : query.OrderByDescending(i => i.Email);
                    break;
                case 3:
                    query = sortDirection == "asc"
                        ? query.OrderBy(i => i.RequestDate)
                        : query.OrderByDescending(i => i.RequestDate);
                    break;
                default:
                    query = query.OrderByDescending(i => i.RequestDate); // Default sorting
                    break;
            }
        }
        #endregion

    }
}
