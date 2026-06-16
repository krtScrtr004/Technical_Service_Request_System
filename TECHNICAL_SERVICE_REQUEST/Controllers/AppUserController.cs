//using ImageResizer;
using Microsoft.Ajax.Utilities;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using Microsoft.AspNet.Identity.Owin;
using Serilog;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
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
    [RoutePrefix("User")]
    public class AppUserController : BaseController
    {
        public UserManager<ApplicationUser> UserManager { get; private set; }

        public AppUserController()
            : this(
                  new UserManager<ApplicationUser>(
                      new UserStore<ApplicationUser>(new ApplicationDbContext())
                  )
              )
        { }

        public AppUserController(UserManager<ApplicationUser> userManager)
        {
            UserManager = userManager;
        }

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
                Log.Error(ex, $"An error occured while loading accounts list page: {ex.Message}");
                return View("Error", "Error");
            }
        }

        [Route("Details/{id}")]
        [Authorize2]
        [AuthenticateUserPrivilege(new int[] { AppUserRoleEnum.STANDARD, AppUserRoleEnum.IT, AppUserRoleEnum.ADMIN })]
        public ActionResult Details(AppUserDetailsViewModel model, int id)
        {
            var currentUser = GetAppUserSession();
            if (currentUser == null)
            {
                throw new HttpException(403, "Forbidden");
            }

            /**
             * If a standard or an IT user tries to access the details of another user, 
             * redirect them to their own details page instead.
             */
            if (id != currentUser.Id &&
                (AppUserRoleEnum.IsStandard(currentUser.RoleId) ||
                 AppUserRoleEnum.IsIT(currentUser.RoleId)))
            {
                return RedirectToAction("Details", new { id = currentUser.Id });
            }

            var user = _db.AppUsers
                .Include(i => i.Role)
                .FirstOrDefault(i => i.Id == id);
            if (user == null)
            {
                throw new HttpException(404, "Not found");
            }

            try
            {
                var registration = _db.AppUserRegistrations
                    .FirstOrDefault(i => i.Id == user.RegistrationId);

                // Populate model with foreign properties
                model.User = user;
                model.Registration = registration;

                ViewBag.CurrentUser = currentUser;
                return View(model);
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"An error occured while loading account details page: {ex.Message}");
                return View("Error", "Error");
            }
        }

        [Route("Create/{id}")]
        [Authorize2]
        [AuthenticateUserPrivilege(new int[] { AppUserRoleEnum.ADMIN })]
        public ActionResult Create(int id)
        {
            var registration = _db.AppUserRegistrations
                .FirstOrDefault(i => i.Id == id);
            if (registration == null)
            {
                throw new HttpException(404, "Not found");
            }

            try
            {
                return View(new AppUserCreateViewModel
                {
                    Registration = registration
                });
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"An error occured while loading account create page: {ex.Message}");
                return View("Error", "Error");
            }

        }

        [Route("Create/{id}")]
        [Authorize2]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthenticateUserPrivilege(new int[] { AppUserRoleEnum.ADMIN })]
        public ActionResult Create(AppUserCreateViewModel appUserCreateViewModel, int id)
        {
            var currentUser = GetAppUserSession();
            if (currentUser == null)
            {
                throw new HttpException(403, "Forbidden");
            }
            ViewBag.CurrentUser = currentUser;

            var registrationFiller = new AppUserRegistration()
            {
                Id = id,
                FirstName = appUserCreateViewModel.FirstName,
                MiddleName = appUserCreateViewModel.MiddleName,
                LastName = appUserCreateViewModel.LastName,
                ExtensionName = appUserCreateViewModel.ExtensionName,
                Email = appUserCreateViewModel.Email,
                ContactNumber = appUserCreateViewModel.ContactNumber,
                Office = appUserCreateViewModel.Office,
                Position = appUserCreateViewModel.Position
            };

            if (id < 1)
            {
                TempData["alertModal"] = new AlertModalUtility()
                {
                    Title = "Error",
                    Message = "Invalid registration request.",
                    Status = AlertModalStatus.Error
                };
                return View(new AppUserCreateViewModel()
                {
                    Registration = registrationFiller
                });
            }

            var registration = _db.AppUserRegistrations
                .FirstOrDefault(i => i.Id == id);
            if (registration == null)
            {
                TempData["alertModal"] = new AlertModalUtility()
                {
                    Title = "Error",
                    Message = "Registration request not found.",
                    Status = AlertModalStatus.Error
                };
                return View(new AppUserCreateViewModel()
                {
                    Registration = registrationFiller
                });
            }
            appUserCreateViewModel.Registration = registration;

            if (!ModelState.IsValid)
            {
                var errors = GetModelStateErrors();
                Log.Warning($"Model state is invalid: {errors}");
                return View(appUserCreateViewModel);
            }

            using (var transaction = _db.Database.BeginTransaction())
            {
                try
                {
                    var isEmailTaken = _db.AppUsers
                        .Count(I => I.Email == appUserCreateViewModel.Email);
                    if (isEmailTaken > 0)
                    {
                        TempData["alertModal"] = new AlertModalUtility()
                        {
                            Title = "Error",
                            Message = "Email has already been taken.",
                            Status = AlertModalStatus.Error
                        };
                        return View(appUserCreateViewModel);
                    }

                    var user = new AppUser
                    {
                        Email = appUserCreateViewModel.Email.Trim(),
                        FirstName = appUserCreateViewModel.FirstName.Trim().ToUpper(),
                        MiddleName = appUserCreateViewModel.MiddleName?.Trim().ToUpper(),
                        LastName = appUserCreateViewModel.LastName.Trim().ToUpper(),
                        ExtensionName = appUserCreateViewModel.ExtensionName?.Trim().ToUpper(),
                        Office = appUserCreateViewModel.Office?.Trim().ToUpper(),
                        Position = appUserCreateViewModel.Position?.Trim().ToUpper(),
                        RegistrationDate = DateTime.Now,
                        ExpiryDate = appUserCreateViewModel.ExpiryDate,
                        RegistrationId = registration.Id,
                        ContactNumber = appUserCreateViewModel.ContactNumber.Trim(),
                        IsActive = true,
                        RoleId = appUserCreateViewModel.RoleId
                    };

                    _db.AppUsers.Add(user);
                    registration.IsApproved = true; // Mark user registration - approved 

                    // Generate code for password
                    string getcode = user.RegistrationDate.Value.ToString("yyMMddHHmm");
                    // Convert the generated code to hexadecimal (form)at to make it more complex and less predictable
                    string code = String.Format("{0:X}", Convert.ToInt64(getcode));

                    // Replace "Ñ" with "N" in the last name to avoid issues with usernames
                    user.LastName = user.LastName.Replace("Ñ", "N");

                    // Update the registration with the generated username and code
                    user.Code = code;

                    this.CreateApplicationUser(ref appUserCreateViewModel, user, code);

                    // this.SendEmailUponCreation(registration, code);

                    _db.Entry(registration).State = EntityState.Modified;
                    _db.SaveChanges();

                    transaction.Commit();

                    var enc = Custom.Controllers.EncryptionHelper.Encrypt(user.Id.ToString());

                    Log.Information($"Registration created successfully for registration ID {user.Id} by admin ID {currentUser.Id}.");
                    return RedirectToAction(
                        "Success",
                        "User",
                        new { userId = enc }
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

                    Log.Error($"An error occurred while creating registration for registration request ID {id} by admin ID {currentUser.Id}: {ex.Message}");
                    ModelState.AddModelError("", "An error occurred while making a request: " + ex.Message);

                    return View(appUserCreateViewModel);
                }
            }
        }

        private void CreateApplicationUser(ref AppUserCreateViewModel model, AppUser appUser, string code)
        {
            var previousValidator = UserManager.UserValidator;
            bool roleCreatedByThisCall = false;
            string roleName = AppUserRoleEnum.DisplayName(appUser.RoleId);

            try
            {
                using (var userStore = new UserStore<ApplicationUser>(_db))
                using (var localUserManager = new UserManager<ApplicationUser>(userStore))
                {
                    // Permit special chars for this operation only
                    localUserManager.UserValidator = new UserValidator<ApplicationUser>(localUserManager)
                    {
                        AllowOnlyAlphanumericUserNames = false,
                        RequireUniqueEmail = true
                    };

                    var username = model.Email;
                    var pass = code;
                    var user = new ApplicationUser() { UserName = username, Email = model.Email };

                    var result = localUserManager.Create(user, pass);
                    if (!result.Succeeded)
                    {
                        throw new InvalidOperationException("Create user failed: " + string.Join(", ", result.Errors));
                    }

                    var roleManager = new RoleManager<IdentityRole>(new RoleStore<IdentityRole>(_db));
                    if (!roleManager.RoleExists(roleName))
                    {
                        var createRoleResult = roleManager.Create(new IdentityRole(roleName));
                        if (!createRoleResult.Succeeded)
                            throw new InvalidOperationException("Create role failed: " + string.Join(", ", createRoleResult.Errors));
                        roleCreatedByThisCall = true;
                    }

                    var createdUser = localUserManager.FindByEmail(user.Email);
                    if (createdUser == null)
                    {
                        throw new InvalidOperationException("Created user not found in DB.");
                    }

                    var addRoleResult = localUserManager.AddToRole(createdUser.Id, roleName);
                    if (!addRoleResult.Succeeded)
                    {
                        throw new InvalidOperationException("AddToRole failed: " + string.Join(", ", addRoleResult.Errors));
                    }
                }
            }
            catch
            {
                // Attempt to rollback partial changes
                try
                {
                    RollbackCreatedUser(model.Email, roleName, roleCreatedByThisCall);
                }
                catch
                {
                    Log.Error("An error occured while attempting to rollback created asp user. Email: " + model.Email);
                }

                throw; // rethrow to caller so they know operation failed
            }
            finally
            {
                // restore the original validator
                UserManager.UserValidator = previousValidator;
            }
        }

        private void RollbackCreatedUser(string userName, string roleName, bool roleCreatedByThisCall)
        {
            // find user
            var user = UserManager.FindByName(userName);
            if (user != null)
            {
                // remove role assignment(s)
                if (UserManager.IsInRole(user.Id, roleName))
                {
                    UserManager.RemoveFromRole(user.Id, roleName);
                }

                // delete user (removes AspNetUser*, claims/logins)
                UserManager.Delete(user);
            }

            // remove role if we created it here and it's unused
            if (roleCreatedByThisCall)
            {
                var rm = new RoleManager<IdentityRole>(new RoleStore<IdentityRole>(_db));
                var role = rm.FindByName(roleName);
                if (role != null)
                {
                    // only delete if no users assigned
                    var usersInRole = _db.Set<IdentityUserRole>().Any(ur => ur.RoleId == role.Id);
                    if (!usersInRole)
                    {
                        rm.Delete(role);
                    }
                }
            }
        }

        private void UpdateUserRoles(AppUser appUser, string privilegeName)
        {
            var user = UserManager.FindByEmail(appUser.Email);
            if (user != null)
            {
                // ensure role exists
                var roleManager = new RoleManager<IdentityRole>(new RoleStore<IdentityRole>(_db));
                if (!roleManager.RoleExists(privilegeName))
                {
                    var createRoleResult = roleManager.Create(new IdentityRole(privilegeName));
                    if (!createRoleResult.Succeeded)
                    {
                        throw new Exception("Failed to create role: " + string.Join(", ", createRoleResult.Errors));
                    }
                }

                // remove all current roles (or remove specific ones)
                var currentRoles = UserManager.GetRoles(user.Id).ToArray();
                if (currentRoles.Any())
                {
                    var removeResult = UserManager.RemoveFromRoles(user.Id, currentRoles);
                    if (!removeResult.Succeeded)
                    {
                        throw new Exception("Failed to remove user roles: " + string.Join(", ", removeResult.Errors));
                    }
                }

                // add new role
                var addResult = UserManager.AddToRole(user.Id, privilegeName);
                if (!addResult.Succeeded)
                {
                    throw new Exception("Failed to add role: " + string.Join(", ", addResult.Errors));
                }

                // Update security stamp to invalidate existing cookies (forces re-login on all devices)
                UserManager.UpdateSecurityStamp(user.Id);
            }
        }

        [Route("Edit/{id}")]
        [Authorize2]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(AppUserEditViewModel appUserEditViewModel, int id)
        {
            using (var transaction = _db.Database.BeginTransaction())
            {
                var userSession = GetAppUserSession();

                var user = _db.AppUsers.FirstOrDefault(i => i.Id == id);
                var registration = _db.AppUserRegistrations.FirstOrDefault(i => i.Id == user.RegistrationId);
                try
                {
                    if (id < 1)
                    {
                        throw new Exception("Invalid user request Id.");
                    }

                    if (user == null || registration == null)
                    {
                        throw new Exception("User not found.");
                    }

                    // Model state validation
                    if (!ModelState.IsValid)
                    {
                        throw new Exception("Model state is invalid.");
                    }

                    // Confirm password before allowing any changes to be made to the user's information
                    if (!ConfirmUserPassword(user, appUserEditViewModel.ConfirmPassword))
                    {
                        ModelState.AddModelError("ConfirmPassword", "Invalid password.");
                        throw new Exception("Invalid password.");
                    }

                    // If the email is being updated, also confirm that the new email is not already taken by another user
                    if (UpdateUserInformation(ref user, ref appUserEditViewModel))
                    {
                        _db.SaveChanges();
                        transaction.Commit();
                    }

                    Log.Information($"User information with id: {id} updated successfully.");
                    return RedirectToAction("Details", new { id = id });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    if (user != null && !string.IsNullOrEmpty(appUserEditViewModel.Password))
                    {
                        RollbackUserPassword(new AppUser
                        {
                            Email = appUserEditViewModel.Email
                        }, user?.Code);
                    }

                    Log.Error(ex, $"An error occurred while editing user with ID {id} by user ID {userSession.Id.ToString() ?? "Unknown"}.");
                }

                ViewBag.CurrentUser = userSession;
                ViewBag.OpenEditModal = true;
                return View("Details", new AppUserDetailsViewModel
                {
                    User = user,
                    Registration = registration
                });
            }
        }

        private bool ConfirmUserPassword(AppUser user, string givenPPassword)
        {
            var userSession = GetAppUserSession();
            var appUser = AppUserRoleEnum.IsAdmin(userSession.RoleId)
                ? UserManager.FindByEmail(userSession.Email)
                : UserManager.FindByEmail(user.Email);
            if (appUser == null)
            {
                throw new Exception("Associated application user not found.");
            }
            return UserManager.CheckPassword(appUser, givenPPassword);
        }

        private bool UpdateUserInformation(ref AppUser user, ref AppUserEditViewModel appUserEditViewModel)
        {
            var hasUpdated = false;

            var id = user.Id;

            var oldFirstName = user.FirstName;
            var oldMiddleName = user.MiddleName;
            var oldLastName = user.LastName;
            var oldExtensionName = user.ExtensionName;
            var oldEmail = user.Email;
            var oldContactNumber = user.ContactNumber;
            var oldOffice = user.Office;
            var oldPosition = user.Position;
            var oldExpiryDate = user.ExpiryDate;

            if (!String.Equals(appUserEditViewModel.FirstName, oldFirstName, StringComparison.OrdinalIgnoreCase))
            {
                user.FirstName = appUserEditViewModel.FirstName.Trim().ToUpper();
                hasUpdated = true;
            }
            if (!String.Equals(appUserEditViewModel.MiddleName, oldMiddleName, StringComparison.OrdinalIgnoreCase))
            {
                user.MiddleName = appUserEditViewModel.MiddleName?.Trim().ToUpper();
                hasUpdated = true;
            }
            if (!String.Equals(appUserEditViewModel.LastName, oldLastName, StringComparison.OrdinalIgnoreCase))
            {
                user.LastName = appUserEditViewModel.LastName.Trim().ToUpper();
                hasUpdated = true;
            }
            if (!String.Equals(appUserEditViewModel.ExtensionName, oldExtensionName, StringComparison.OrdinalIgnoreCase))
            {
                user.ExtensionName = appUserEditViewModel.ExtensionName?.Trim().ToUpper();
                hasUpdated = true;
            }
            if (!String.Equals(appUserEditViewModel.Email, oldEmail, StringComparison.OrdinalIgnoreCase))
            {
                // Check if email is already taken by another user
                var email = appUserEditViewModel.Email;
                var isEmailTaken = _db.AppUsers
                    .Count(i => i.Id != id && i.Email == email);
                if (isEmailTaken > 0)
                {
                    ModelState.AddModelError("Email", "Email has already been taken.");
                    throw new Exception("Email has already been taken.");
                }
                user.Email = appUserEditViewModel.Email.Trim();
                hasUpdated = true;
            }
            if (!String.Equals(appUserEditViewModel.ContactNumber, oldContactNumber, StringComparison.OrdinalIgnoreCase))
            {
                user.ContactNumber = appUserEditViewModel.ContactNumber.Trim();
                hasUpdated = true;
            }
            if (!String.Equals(appUserEditViewModel.Office, oldOffice, StringComparison.OrdinalIgnoreCase))
            {
                user.Office = appUserEditViewModel.Office.Trim();
                hasUpdated = true;
            }
            if (!String.Equals(appUserEditViewModel.Position, oldPosition, StringComparison.OrdinalIgnoreCase))
            {
                user.Position = appUserEditViewModel.Position.Trim();
                hasUpdated = true;
            }
            if (appUserEditViewModel.ExpiryDate != null && oldExpiryDate != appUserEditViewModel.ExpiryDate)
            {
                user.ExpiryDate = appUserEditViewModel.ExpiryDate;
                hasUpdated = true;
            }

            // Update the password if it has been changed
            if (!string.IsNullOrEmpty(appUserEditViewModel.Password))
            {
                UpdateUserPassword(user, appUserEditViewModel.Password);
                hasUpdated = true;
            }

            if (hasUpdated)
            {
                _db.Entry(user).State = EntityState.Modified;
            }

            return hasUpdated;
        }

        private void UpdateUserPassword(AppUser user, string newPassword)
        {
            var userManager = HttpContext.GetOwinContext().GetUserManager<ApplicationUserManager>();
            var appUser = userManager.FindByEmail(user.Email);
            if (appUser == null)
            {
                throw new Exception("Associated application user not found.");
            }
            var token = userManager.GeneratePasswordResetToken(appUser.Id);
            var result = userManager.ResetPassword(appUser.Id, token, newPassword);
            if (!result.Succeeded)
            {
                throw new Exception("Failed to reset password: " + string.Join(", ", result.Errors));
            }
        }

        private void RollbackUserPassword(AppUser user, string oldPassword)
        {
            var userManager = HttpContext.GetOwinContext().GetUserManager<ApplicationUserManager>();
            var appUser = userManager.FindByEmail(user.Email);
            if (appUser == null)
            {
                Log.Error($"Rollback failed: Associated application user not found for email {user.Email}");
                return;
            }
            try
            {
                var token = userManager.GeneratePasswordResetToken(appUser.Id);
                var result = userManager.ResetPassword(appUser.Id, token, oldPassword);
                if (!result.Succeeded)
                {
                    Log.Error($"Rollback failed: Unable to reset password for user with email {user.Email}. Errors: {string.Join(", ", result.Errors)}");
                }
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"An error occurred while rolling back password for user with email {user.Email}: {ex.Message}");
            }
        }

        [Route("Success/")]
        [Authorize2]
        [AuthenticateUserPrivilege(new int[] { AppUserRoleEnum.STANDARD, AppUserRoleEnum.IT, AppUserRoleEnum.ADMIN })]
        public ActionResult Success(string userId)
        {
            // TODO: Send the link to the user for their successful account creation review
            try
            {
                // Decrypt the user ID from the query string
                var dec = Custom.Controllers.EncryptionHelper.Decrypt(userId);
                int? id = Int32.Parse(dec);
                if (!id.HasValue)
                {
                    throw new HttpException(403, "Forbidden");
                }

                // Find the registration by the decrypted id
                var user = _db.AppUsers
                    .FirstOrDefault(i => i.Id == id);
                if (user == null)
                {
                    throw new HttpException(404, "Not found");
                }

                return View(new AppUserCreateViewModel
                {
                    User = user
                });
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"An error occurred while loading account creation success page: {ex.Message}");
                return RedirectToAction("NotFound", "Error");
            }
        }

        [Route("ManagePrivilege/{id}")]
        [Authorize2]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthenticateUserPrivilege(new int[] { AppUserRoleEnum.ADMIN })]
        public ActionResult ManagePrivilege(int id, int update_privilege) // update_privilege -> name attribute of the select element
        {
            if (id < 1)
            {
                throw new HttpException(403, "Forbidden");
            }

            using (var transaction = _db.Database.BeginTransaction())
            {
                var validPrivilegeIds = new List<int>
                    {
                        AppUserRoleEnum.ADMIN,
                        AppUserRoleEnum.IT,
                        AppUserRoleEnum.STANDARD
                    };
                if (!validPrivilegeIds.Contains(update_privilege))
                {
                    throw new Exception("Invalid privilege Id.");
                }

                var user = _db.AppUsers
                    .FirstOrDefault(r => r.Id == id);
                if (user == null)
                {
                    throw new HttpException(404, "Not found");
                }

                try
                {
                    // Check for active service when user is an IT
                    if (AppUserRoleEnum.IsIT(user.RoleId) && IsTechnicianBusy(user.Id))
                    {
                        TempData["AlertModal"] = new AlertModalUtility
                        {
                            Title = "Error",
                            Message = "Cannot modify user privilege with an active service.",
                            Status = AlertModalStatus.Error
                        };
                        return RedirectToAction("Details", new { id = id });
                    }

                    // Check if user does not have the privilege that is being updated
                    if (user.RoleId != update_privilege)
                    {
                        user.RoleId = update_privilege;

                        _db.Entry(user).State = EntityState.Modified;
                        var roleName = AppUserRoleEnum.DisplayName(update_privilege);
                        _db.Notifications.Add(new Notification()
                        {
                            Title = "Privilege Update",
                            Message = "Your privilege has been updated to " + roleName + ". Please log in again in order for this change to take effect.",
                            RecipientId = user.Id,
                            IsRead = false,
                            IsActive = true,
                            ForAdmin = false,
                            ForIT = false,
                            CreatedAt = DateTime.Now
                        });

                        // Update user roles based on the new privilege
                        UpdateUserRoles(user, roleName);

                        _db.SaveChanges();
                        transaction.Commit();

                        // Notify user 
                        (new NotificationService()).RefreshUserUi(user.Id);

                        TempData["AlertModal"] = new AlertModalUtility
                        {
                            Title = "Success",
                            Message = "User privilege updated successfully.",
                            Status = AlertModalStatus.Success
                        };
                        Log.Information($"User privilege updated successfully for registration ID {user.Id} by admin ID {GetAppUserSession()?.Id.ToString() ?? "Unknown"}. New privilege: {roleName}");
                    }
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    Log.Error(ex, $"An error occurred while updating user privilege for registration ID {user.Id} by admin ID {GetAppUserSession()?.Id.ToString() ?? "Unknown"}.");
                    TempData["AlertModal"] = new AlertModalUtility
                    {
                        Title = "Error",
                        Message = "An error occured. Please try again.",
                        Status = AlertModalStatus.Error
                    };
                    ModelState.AddModelError("", "An error occurred while making a request: " + ex.Message);
                }
            }

            return RedirectToAction("Details", new { id = id });
        }

        [Route("Deactivate/{id}")]
        [Authorize2]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthenticateUserPrivilege(new int[] { AppUserRoleEnum.ADMIN })]
        public ActionResult Deactivate(AppUserDeactivationViewModel deactivation, int id)
        {
            using (var transaction = _db.Database.BeginTransaction())
            {
                try
                {
                    if (id < 1)
                    {
                        throw new Exception("Invalid registration ID.");
                    }

                    var currentUser = _db.AppUsers
                        .FirstOrDefault(x => x.Email == User.Identity.Name);
                    if (currentUser == null)
                    {
                        throw new Exception("You do not have permission to perform this action.");
                    }

                    var user = _db.AppUsers
                        .FirstOrDefault(i => i.Id == id);
                    if (user == null)
                    {
                        Log.Warning($"Attempt to deactivate non-existent user with ID {id} by admin ID {currentUser.Id}.");
                        TempData["alertModal"] = new AlertModalUtility()
                        {
                            Title = "Error",
                            Message = "Registration not found.",
                            Status = AlertModalStatus.Error
                        };
                        return View(id);
                    }

                    // Check for active service when user is an IT
                    if (AppUserRoleEnum.IsIT(user.RoleId) && IsTechnicianBusy(user.Id))
                    {
                        TempData["AlertModal"] = new AlertModalUtility
                        {
                            Title = "Error",
                            Message = "Cannot deactivate a user with an active service.",
                            Status = AlertModalStatus.Error
                        };
                        return RedirectToAction("Details", new { id = id });
                    }

                    var DEACTIVATION_REMARKS_DEFAULT = "Deactivated by " + currentUser.FirstName + " " + currentUser.LastName;

                    user.IsActive = false;
                    user.DeactivatedRemarks = !string.IsNullOrEmpty(deactivation.Remark.Trim())
                        ? deactivation.Remark.Trim()
                        : DEACTIVATION_REMARKS_DEFAULT;
                    user.DeactivatedById = currentUser.Id;

                    _db.Entry(user).State = EntityState.Modified;
                    _db.SaveChanges();

                    transaction.Commit();

                    TempData["alertModal"] = new AlertModalUtility()
                    {
                        Title = "Success",
                        Message = "You have successfully deactivated this account.",
                        Status = AlertModalStatus.Success
                    };
                    Log.Information($"User with ID {user.Id} deactivated successfully by admin ID {currentUser.Id}.");
                    return RedirectToAction("Index", "User");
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
                    Log.Error(ex, $"An error occurred while deactivating registration with ID {id} by admin ID {GetAppUserSession()?.Id.ToString() ?? "Unknown"}.");
                    ModelState.AddModelError("", "An error occurred while making a request: " + ex.Message);
                    return View(id);
                }
            }
        }

        #region API
        [Route("GetUsers/")]
        [Authorize2]
        [HttpGet]
        [AuthenticateUserPrivilege(new int[] { AppUserRoleEnum.ADMIN })]
        public ActionResult GetUsers()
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

                if (!AppUserRoleEnum.IsAdmin(associatedUser.RoleId))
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

                int[] roleTypeFilters = !string.IsNullOrEmpty(Request["roleTypeFilter"])
                    ? Request["roleTypeFilter"]
                        .Split(',')
                        .Select(int.Parse)
                        .ToArray()
                    : new int[] { };

                var query = _db.AppUsers
                    .Include(i => i.Role)
                    .Where(i => i.IsActive == true);

                // Apply role type filter
                if (roleTypeFilters.Length > 0 && roleTypeFilters[0] > 0)
                {
                    query = this.ApplyRoleTypeFilter(query, roleTypeFilters);
                }

                var recordsTotal = query.Count();

                // Apply search filter
                if (!string.IsNullOrEmpty(searchValue))
                {
                    query = this.ApplySearchFilter(query, searchValue);
                }
                var recordsFiltered = query.Count();

                // Apply sorting
                if (!string.IsNullOrEmpty(sortColumn) && !string.IsNullOrEmpty(sortDirection))
                {
                    query = this.ApplySorting(query, sortColumn, sortDirection);
                }
                else
                {
                    query = query.OrderBy(i => i.LastName); // Default sorting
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
                        i.ContactNumber,
                        Role = i.Role.Name,
                        i.IsActive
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
                Log.Error(ex, $"An error occurred while fetching user data by admin ID {GetAppUserSession()?.Id.ToString() ?? "Unknown"}.");
                return Json(
                    new { success = false, message = ex.Message },
                    JsonRequestBehavior.AllowGet
                );
            }
        }

        private IQueryable<AppUser> ApplyRoleTypeFilter(IQueryable<AppUser> query, int[] roleTypeNumValues)
        {
            return query.Where(q =>
                roleTypeNumValues.Contains(q.RoleId)
            ).AsQueryable();
        }

        private IQueryable<AppUser> ApplySearchFilter(IQueryable<AppUser> query, string searchValue)
        {
            return query.Where(q =>
                q.FirstName.Contains(searchValue) ||
                q.MiddleName.Contains(searchValue) ||
                q.LastName.Contains(searchValue) ||
                q.Email.Contains(searchValue) ||
                q.ContactNumber.Contains(searchValue) ||
                q.Role.Name.Contains(searchValue)
            ).AsQueryable();
        }

        private IQueryable<AppUser> ApplySorting(IQueryable<AppUser> query, string sortColumn, string sortDirection)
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
                        ? query.OrderBy(i => i.ContactNumber)
                        : query.OrderByDescending(i => i.ContactNumber);
                    break;
                case 4:
                    query = sortDirection == "asc"
                        ? query.OrderBy(i => i.Role.Name)
                        : query.OrderByDescending(i => i.Role.Name);
                    break;
                default:
                    query = query.OrderBy(i => i.LastName); // Default sorting
                    break;
            }
            return query;
        }

        [Route("DenyRegistration/{id}")]
        [Authorize2]
        [AuthenticateUserPrivilege(new int[] { AppUserRoleEnum.ADMIN })]
        public ActionResult DenyRegistration(int id)
        {
            try
            {
                if (id < 1)
                {
                    throw new Exception("Invalid user request Id.");
                }

                var registration = _db.AppUserRegistrations
                    .FirstOrDefault(r => r.Id == id);
                if (registration == null)
                {
                    throw new Exception("User request not found.");
                }

                registration.IsDenied = true;
                registration.IsApproved = false;
                _db.Entry(registration).State = EntityState.Modified;
                _db.SaveChanges();

                Log.Information($"User request with ID {id} denied successfully by admin ID {GetAppUserSession()?.Id.ToString() ?? "Unknown"}.");
                return Json(new
                {
                    success = true,
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Log.Error(ex, $"An error occurred while denying user request with ID {id} by admin ID {GetAppUserSession()?.Id.ToString() ?? "Unknown"}.");
                return Json(new
                {
                    succes = false,
                    error = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        #endregion

        #region Helper

        private bool IsTechnicianBusy(int technicianId)
        {
            var activeStatusIds = RequestStatusEnum.GetActiveStatusIds();
            var nonAssistedRequestIds = RequestTypeEnum.GetNonAssistedServiceIds();

            return _db.Requests.Any(r =>
                r.StatusId.HasValue &&
                activeStatusIds.Contains(r.StatusId.Value) &&
                r.TypeId.HasValue &&
                !nonAssistedRequestIds.Contains(r.TypeId.Value) &&
                r.Histories
                    .OrderByDescending(h => h.UpdatedAt)
                    .Select(h => h.ActionTakenById)
                    .FirstOrDefault() == technicianId
            );
        }

        #endregion
    }
}
