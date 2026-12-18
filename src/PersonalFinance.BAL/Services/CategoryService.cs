using System.Collections.Generic;
using PersonalFinance.BAL.Interfaces;
using PersonalFinance.BAL.Validation;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Interfaces;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.BAL.Services
{
    public sealed class CategoryService : ServiceBase, ICategoryService
    {
        public const int MaxNameLength = 50;

        public CategoryService(IUnitOfWorkFactory unitOfWorkFactory) : base(unitOfWorkFactory) { }

        public long Create(long userId, CreateCategoryRequest request)
        {
            ValidateUser(userId);
            Required(request);
            Guard.DefinedEnum(request.CategoryType, "Category type");

            var normalized = new CreateCategoryRequest
            {
                CategoryName = Guard.RequiredText(request.CategoryName, "Category name", MaxNameLength),
                CategoryType = request.CategoryType
            };

            return Write(uow => uow.Categories.Create(userId, normalized));
        }

        public void Deactivate(long userId, long categoryId)
        {
            ValidateUser(userId);
            Guard.Id(categoryId, "Category id");
            Write(uow => uow.Categories.Deactivate(userId, categoryId));
        }

        public IReadOnlyList<Category> GetAll(long userId, CategoryType? categoryType = null)
        {
            ValidateUser(userId);
            if (categoryType.HasValue) Guard.DefinedEnum(categoryType.Value, "Category type");

            return Read(uow => uow.Categories.GetAll(userId, categoryType));
        }
    }
}
