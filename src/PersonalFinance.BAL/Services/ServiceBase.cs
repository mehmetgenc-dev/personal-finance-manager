using System;
using PersonalFinance.BAL.Validation;
using PersonalFinance.Entities.Exceptions;
using PersonalFinance.Entities.Interfaces;

namespace PersonalFinance.BAL.Services
{
    /// <summary>
    /// Opens one unit of work per business operation.
    /// Reads never commit; writes commit only when the whole operation succeeded.
    /// </summary>
    public abstract class ServiceBase
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;

        protected ServiceBase(IUnitOfWorkFactory unitOfWorkFactory)
        {
            _unitOfWorkFactory = unitOfWorkFactory ?? throw new ArgumentNullException(nameof(unitOfWorkFactory));
        }

        protected T Read<T>(Func<IUnitOfWork, T> query)
        {
            using (var uow = _unitOfWorkFactory.Create())
            {
                return query(uow);
            }
        }

        protected T Write<T>(Func<IUnitOfWork, T> command)
        {
            using (var uow = _unitOfWorkFactory.Create())
            {
                var result = command(uow);
                uow.Commit();
                return result;
            }
        }

        protected void Write(Action<IUnitOfWork> command)
        {
            Write(uow =>
            {
                command(uow);
                return true;
            });
        }

        protected static void ValidateUser(long userId)
        {
            Guard.Id(userId, "User id");
        }

        protected static T Required<T>(T request) where T : class
        {
            if (request == null)
            {
                throw Guard.Invalid(ErrorCodes.InvalidArgument, "Request body is required.");
            }

            return request;
        }
    }
}
