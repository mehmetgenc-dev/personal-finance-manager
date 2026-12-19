namespace PersonalFinance.Entities.Requests
{
    /// <summary>Creates a new user account.</summary>
    public class RegisterRequest
    {
        /// <summary>Login name. Stored in lower case.</summary>
        public string Email { get; set; }

        public string FullName { get; set; }

        /// <summary>8-128 characters with at least one letter and one digit.</summary>
        public string Password { get; set; }
    }

    /// <summary>E-mail and password login.</summary>
    public class LoginRequest
    {
        public string Email { get; set; }
        public string Password { get; set; }
    }
}
