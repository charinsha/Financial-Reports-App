using System.Collections.Generic;

namespace FinancialReportsApp.Models
{
    public class ExpenseItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public bool IsActive { get; set; }

        public Category Category { get; set; } = null!;
        public List<Expense> Expenses { get; set; } = new();
    }
}
