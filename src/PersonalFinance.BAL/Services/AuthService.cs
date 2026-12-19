using System;
using System.Linq;
using System.Text.RegularExpressions;
using PersonalFinance.BAL.Interfaces;
using PersonalFinance.BAL.Security;
using PersonalFinance.BAL.Validation;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Interfaces;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.BAL.Services
{
    /// <summary>
    /// Registration and login. Issuing tokens is left to the API layer;
    /// this service only answers "who is this user and is the password right".
    /// </summary>
    public sealed class AuthService : ServiceBase, IAuthService
    {
        public const int MaxEmailLength = 150;
        public const int MaxFullNameLength = 100;
        public const int MinPasswordLength = 8;
        public const int MaxPasswordLength = 128;

        private const string InvalidCredentialsMessage = "E-mail or password is incorrect.";

        private static readonly Regex EmailPattern =
            new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private readonly IPasswordHasher _hasher;
        private readonly Lazy<string> _dummyHash;

        public AuthService(IUnitOfWorkFactory unitOfWorkFactory, IPasswordHasher hasher)
            : base(unitOfWorkFactory)
        {
            _hasher = hasher ?? throw new ArgumentNullException(nameof(hasher));

            // Used for unknown e-mails, so the response time does not reveal which addresses exist
            _dummyHash = new Lazy<string>(() => _hasher.Hash(Guid.NewGuid().ToString("N")));
        }

        public UserProfile Register(RegisterRequest request)
        {
            Required(request);
            var email = NormalizeEmail(request.Email);
            var fullName = Guard.RequiredText(request.FullName, "Full name", MaxFullNameLength);
            ValidatePassword(request.Password);

            // Hash before opening the connection: it is slow on purpose
            var hash = _hasher.Hash(request.Password);

            return Write(uow =>
            {
                var userId = uow.Users.Register(email, fullName, hash);
                return uow.Users.GetById(userId);
            });
        }

        public UserProfile Login(LoginRequest request)
        {
            Required(request);
            var email = NormalizeEmail(request.Email);
            if (string.IsNullOrEmpty(request.Password))
            {
                throw Guard.Invalid(ErrorCodes.InvalidArgument, "Password is required.");
            }

            var credentials = Read(uow => uow.Users.FindCredentials(email));
            var valid = _hasher.Verify(request.Password, credentials?.PasswordHash ?? _dummyHash.Value);

            if (credentials == null || !valid)
            {
                // Same answer for "unknown e-mail" and "wrong password"
                throw new UnauthorizedException(ErrorCodes.InvalidCredentials, InvalidCredentialsMessage);
            }

            return Write(uow =>
            {
                uow.Users.RecordLogin(credentials.UserId);
                return uow.Users.GetById(credentials.UserId);
            });
        }

        public UserProfile GetProfile(long userId)
        {
            ValidateUser(userId);
            var profile = Read(uow => uow.Users.GetById(userId));
            if (profile == null)
            {
                throw new NotFoundException(ErrorCodes.UserNotFound, "User " + userId + " was not found.");
            }

            return profile;
        }

        internal static string NormalizeEmail(string email)
        {
            var value = Guard.RequiredText(email, "E-mail", MaxEmailLength).ToLowerInvariant();
            if (!EmailPattern.IsMatch(value))
            {
                throw Guard.Invalid(ErrorCodes.InvalidArgument, "E-mail address is not valid.");
            }

            return value;
        }

        internal static void ValidatePassword(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                throw Guard.Invalid(ErrorCodes.InvalidArgument, "Password is required.");
            }

            if (password.Length < MinPasswordLength || password.Length > MaxPasswordLength)
            {
                throw Guard.Invalid(ErrorCodes.WeakPassword,
                    "Password must be " + MinPasswordLength + "-" + MaxPasswordLength + " characters long.");
            }

            if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            {
                throw Guard.Invalid(ErrorCodes.WeakPassword, "Password must contain at least one letter and one digit.");
            }
        }
    }
}
