using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using TECHNICAL_SERVICE_REQUEST.Models;

namespace TECHNICAL_SERVICE_REQUEST.Services
{
    public class AppUserService
    {
        public static AppUserEditViewModel ToAppUserEditViewModel(AppUserDetailsViewModel userDetails)
        {
            return new AppUserEditViewModel
            {
                Id = userDetails.User.Id,
                FirstName = userDetails.User.FirstName,
                LastName = userDetails.User.LastName,
                MiddleName = userDetails.User.MiddleName,
                ExtensionName = userDetails.User.ExtensionName,
                Email = userDetails.User.Email,
                ContactNumber = userDetails.User.ContactNumber,
                Office = userDetails.User.Office,
                Position = userDetails.User.Position,
                ExpiryDate = userDetails.User.ExpiryDate
            };
        }
    }
}