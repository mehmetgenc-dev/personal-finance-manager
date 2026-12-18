using System.Collections.Generic;
using Oracle.ManagedDataAccess.Client;
using PersonalFinance.DAL.Infrastructure;
using PersonalFinance.Entities.Interfaces;
using PersonalFinance.Entities.Enums;
using PersonalFinance.Entities.Models;
using PersonalFinance.Entities.Requests;

namespace PersonalFinance.DAL.Repositories
{
    internal sealed class TransactionRepository : RepositoryBase, ITransactionRepository
    {
        public TransactionRepository(IDbSession session) : base(session) { }

        public long Post(long userId, PostTransactionRequest request)
        {
            using (var cmd = Procedure("pkg_transaction.post_transaction"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_account_id", request.AccountId);
                cmd.AddIn("p_category_id", request.CategoryId);
                cmd.AddIn("p_txn_type", DbEnum.ToDb(request.TransactionType));
                cmd.AddIn("p_amount", request.Amount);
                cmd.AddIn("p_txn_date", request.TransactionDate);
                cmd.AddIn("p_description", request.Description);
                var id = cmd.AddOut("o_transaction_id", OracleDbType.Int64);

                ExecuteNonQuery(cmd);
                return id.GetLong();
            }
        }

        public long Transfer(long userId, TransferRequest request)
        {
            using (var cmd = Procedure("pkg_transaction.post_transfer"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_from_account_id", request.FromAccountId);
                cmd.AddIn("p_to_account_id", request.ToAccountId);
                cmd.AddIn("p_amount", request.Amount);
                cmd.AddIn("p_txn_date", request.TransactionDate);
                cmd.AddIn("p_description", request.Description);
                var transferRef = cmd.AddOut("o_transfer_ref", OracleDbType.Int64);

                ExecuteNonQuery(cmd);
                return transferRef.GetLong();
            }
        }

        public void Reverse(long userId, long transactionId)
        {
            using (var cmd = Procedure("pkg_transaction.reverse_transaction"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_transaction_id", transactionId);
                ExecuteNonQuery(cmd);
            }
        }

        public Transaction GetById(long userId, long transactionId)
        {
            using (var cmd = CursorFunction("pkg_transaction.get_transaction"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_transaction_id", transactionId);
                var row = QuerySingleOrDefault(cmd, Map);
                return row?.Transaction;
            }
        }

        public PagedResult<Transaction> Search(long userId, TransactionFilter filter)
        {
            filter = filter ?? new TransactionFilter();

            using (var cmd = CursorFunction("pkg_transaction.get_transactions"))
            {
                cmd.AddIn("p_user_id", userId);
                cmd.AddIn("p_account_id", filter.AccountId);
                cmd.AddIn("p_category_id", filter.CategoryId);
                cmd.AddIn("p_txn_type", DbEnum.ToDb(filter.TransactionType));
                cmd.AddIn("p_status", DbEnum.ToDb(filter.Status));
                cmd.AddIn("p_date_from", filter.DateFrom);
                cmd.AddIn("p_date_to", filter.DateTo);
                cmd.AddIn("p_search", string.IsNullOrWhiteSpace(filter.Search) ? null : filter.Search.Trim());
                cmd.AddIn("p_page", filter.Page);
                cmd.AddIn("p_page_size", filter.PageSize);

                var rows = QueryList(cmd, Map);

                var items = new List<Transaction>(rows.Count);
                var total = 0;
                foreach (var row in rows)
                {
                    items.Add(row.Transaction);
                    total = row.TotalCount;
                }

                // Same clamping rules as the package
                var page = filter.Page < 1 ? 1 : filter.Page;
                var pageSize = filter.PageSize < 1 ? 1 : (filter.PageSize > 100 ? 100 : filter.PageSize);

                return new PagedResult<Transaction>(items, total, page, pageSize);
            }
        }

        private static Row Map(OracleDataReader r)
        {
            return new Row
            {
                TotalCount = r.GetInt("TOTAL_COUNT"),
                Transaction = new Transaction
                {
                    TransactionId = r.GetLong("TRANSACTION_ID"),
                    AccountId = r.GetLong("ACCOUNT_ID"),
                    AccountName = r.GetStringOrNull("ACCOUNT_NAME"),
                    CurrencyCode = r.GetStringOrNull("CURRENCY_CODE"),
                    CategoryId = r.GetNullableLong("CATEGORY_ID"),
                    CategoryName = r.GetStringOrNull("CATEGORY_NAME"),
                    TransactionType = r.GetEnum<TransactionType>("TXN_TYPE"),
                    Amount = r.GetDecimal("AMOUNT"),
                    SignedAmount = r.GetDecimal("SIGNED_AMOUNT"),
                    TransactionDate = r.GetDate("TXN_DATE"),
                    Description = r.GetStringOrNull("DESCRIPTION"),
                    TransferRef = r.GetNullableLong("TRANSFER_REF"),
                    Status = r.GetEnum<TransactionStatus>("STATUS"),
                    CreatedAt = r.GetDate("CREATED_AT")
                }
            };
        }

        /// <summary>A transaction plus the window-function total used for paging.</summary>
        private sealed class Row
        {
            public Transaction Transaction { get; set; }
            public int TotalCount { get; set; }
        }
    }
}
