using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using TECHNICAL_SERVICE_REQUEST.Models;

namespace TECHNICAL_SERVICE_REQUEST.Services
{
    public class AppUserService
    {
        public static AppUserEditViewModel ToAppUserEditViewModel(AppUser userDetails)
        {
            return new AppUserEditViewModel
            {
                Id = userDetails.Id,
                FirstName = userDetails.FirstName,
                LastName = userDetails.LastName,
                MiddleName = userDetails.MiddleName,
                ExtensionName = userDetails.ExtensionName,
                Email = userDetails.Email,
                ContactNumber = userDetails.ContactNumber,
                Office = userDetails.Office,
                Position = userDetails.Position,
                ExpiryDate = userDetails.ExpiryDate
            };
        }
    }
}