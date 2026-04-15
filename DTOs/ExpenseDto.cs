namespace FinancialReportsApp.DTOs
{
    public class ExpenseDto
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string? Comment { get; set; }
        public int ExpenseItemId { get; set; }
        public string? ExpenseItemName { get; set; }
        public string? CategoryName { get; set; }

    }
    public class CreateExpenseDto
    {
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string? Comment { get; set; }
        public int ExpenseItemId { get; set; }
    }
    public class UpdateExpenseDto
    {
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string? Comment { get; set; }
        public int ExpenseItemId { get; set; }
    }
    public class DailySummaryDto
    {
        public DateTime Date { get; set; }
        public decimal TotalAmount { get; set; }
        public string Sticker { get; set; } = "Green";
    }
}
