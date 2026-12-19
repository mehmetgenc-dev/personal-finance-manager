using System;

namespace PersonalFinance.Entities.Models
{
    /// <summary>Public user data (never contains the password hash).</summary>
    public class UserProfile
    {
        public long UserId { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }
    }

    /// <summary>
    /// Login data read by the business layer to check a password.
    /// Not exposed by the API.
    /// </summary>
    public class UserCredentials
    {
        public long UserId { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string PasswordHash { get; set; }
    }
}
