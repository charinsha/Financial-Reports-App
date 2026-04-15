using System.Collections.Generic;

namespace FinancialReportsApp.Models
{
    public class Category
    {
        public int Id { get; set;  }
        public string Name { get; set; } = string.Empty;
        public decimal MonthlyBudget { get; set; }
        public bool IsActive { get; set; }
        public List<ExpenseItem> ExpenseItems { get; set; } = new();
    }
}
