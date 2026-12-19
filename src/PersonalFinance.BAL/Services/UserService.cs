using PersonalFinance.BAL.Interfaces;
using PersonalFinance.BAL.Validation;
using PersonalFinance.Entities.Interfaces;

namespace PersonalFinance.BAL.Services
{
    public sealed class UserService : ServiceBase, IUserService
    {
        public const int MaxEmailLength = 150;

        public UserService(IUnitOfWorkFactory unitOfWorkFactory) : base(unitOfWorkFactory) { }

        public long? FindIdByEmail(string email)
        {
            var normalized = Guard.RequiredText(email, "E-mail", MaxEmailLength);
            return Read(uow => uow.Users.FindIdByEmail(normalized));
        }
    }
}
