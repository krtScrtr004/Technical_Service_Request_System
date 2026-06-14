using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using System.Web.Services.Description;
using TECHNICAL_SERVICE_REQUEST.Models;

namespace TECHNICAL_SERVICE_REQUEST.Enumerables
{
    public static class ValueConstants
    {
        public const string VALID_NAME_REGEX = "^[A-Za-z\\s\\-.,'']+$";
        public const string VALID_NAME_REGEX_MESSAGE = "Name must only contain letters, spaces, hyphens ( - ), dots ( . ), commas ( , ), and apostrophes ( ' )";

        public const string VALID_EMAIL_REGEX = "^[a-zA-Z0-9._%+\\-!#$&'*\\/=?^{|}~]+@[a-zA-Z0-9-]+(\\.[a-zA-Z0-9-]+)*\\.[a-zA-Z]{2,}$";
        public const string VALID_EMAIL_REGEX_MESSAGE = "Email must contain a valid local part, followed by @, and a valid domain with a 2-or-more letter extension (e.g., .com, .ph)";

        public const string VALID_PASSWORD_REGEX = "^(?=.*[a-z])(?=.*[A-Z])(?=.*\\d)(?=.*[@$!%*?&])[A-Za-z\\d@$!%*?&]{8,}$";
        public const string VALID_PASSWORD_REGEX_MESSAGE = "Password must be at least 8 characters long and include at least one uppercase letter, one lowercase letter, one digit, and one special character (@$!%*?&).";

        public const string VALID_CONTACT_NUMBER_REGEX = "^[+\\d\\s-]{7,20}$";
        public const string VALID_CONTACT_NUMBER_REGEX_MESSAGE = "Contact number must be between 7 and 20 characters and can include digits, spaces, dashes, and an optional leading plus sign";
    }
   
}