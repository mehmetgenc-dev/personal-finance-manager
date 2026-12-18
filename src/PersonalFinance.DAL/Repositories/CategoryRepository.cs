using System.Collections.Generic;
using Oracle.ManagedDataAccess.Client;
using PersonalFinance.DAL.Infrastructure;
using PersonalFinance.Entities.Interfaces;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.DAL.Repositories
{
    internal sealed class CategoryRepository : RepositoryBase, ICategoryRepository
    {
        public CategoryRepository(IDbSession session) : base(session) { }

        public long Create(long userId, CreateCategoryRequest request)
        {
            using (var cmd = Procedure("pkg_category.create_category"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_category_name", request.CategoryName);
                cmd.AddIn("p_category_type", DbEnum.ToDb(request.CategoryType));
                var id = cmd.AddOut("o_category_id", OracleDbType.Int64);

                ExecuteNonQuery(cmd);
                return id.GetLong();
            }
        }

        public void Deactivate(long userId, long categoryId)
        {
            using (var cmd = Procedure("pkg_category.deactivate_category"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_category_id", categoryId);
                ExecuteNonQuery(cmd);
            }
        }

        public IReadOnlyList<Category> GetAll(long userId, CategoryType? categoryType = null)
        {
            using (var cmd = CursorFunction("pkg_category.get_categories"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_category_type", DbEnum.ToDb(categoryType));
                return QueryList(cmd, r => new Category
                {
                    CategoryId = r.GetLong("CATEGORY_ID"),
                    CategoryName = r.GetStringOrNull("CATEGORY_NAME"),
                    CategoryType = r.GetEnum<CategoryType>("CATEGORY_TYPE"),
                    IsSystem = r.GetYesNo("IS_SYSTEM")
                });
            }
        }
    }
}
