using AutoMapper;
using FinancialReportsApp.Data;
using FinancialReportsApp.DTOs;
using FinancialReportsApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinancialReportsApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExpensesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;

        public ExpensesController(AppDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // GET: api/Expenses
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ExpenseDto>>> GetExpenses(
            [FromQuery] DateTime? date,
            [FromQuery] DateTime? month)
        {
            var query = _context.Expenses
                .Include(t => t.ExpenseItem)
                .ThenInclude(ei => ei.Category)
                .AsQueryable();

            if (date.HasValue)
            {
                query = query.Where(t => t.Date.Date == date.Value.Date);
            }
            else if (month.HasValue)
            {
                var startOfMonth = new DateTime(month.Value.Year, month.Value.Month, 1);
                var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);
                query = query.Where(t => t.Date.Date >= startOfMonth && t.Date.Date <= endOfMonth);
            }

            var expenses = await query.OrderByDescending(t => t.Date).ToListAsync();
            var dtos = _mapper.Map<IEnumerable<ExpenseDto>>(expenses);
            return Ok(dtos);
        }

        [HttpGet("daily-summary/{date}")]
        public async Task<ActionResult<DailySummaryDto>> GetDailySummary(DateTime date)
        {
            var total = await _context.Expenses
                .Where(t => t.Date.Date == date.Date)
                .SumAsync(t => t.Amount);

            string sticker;
            if (total < 500) sticker = "green";
            else if (total <= 2000) sticker = "yellow";
            else sticker = "red";

            return Ok(new DailySummaryDto { Date = date, TotalAmount = total, Sticker = sticker });
        }

        [HttpPost]
        public async Task<ActionResult<ExpenseDto>> CreateExpense(CreateExpenseDto dto)
        {
            // Проверка на активность статьи
            var item = await _context.ExpenseItems.FindAsync(dto.ExpenseItemId);
            if (item == null || !item.IsActive)
                return BadRequest("Выбранная статья неактивна или не существует");

            // Проверка лимита в 1 млн за день
            var dailySum = await _context.Expenses
                .Where(t => t.Date.Date == dto.Date.Date)
                .SumAsync(t => t.Amount);

            if (dailySum + dto.Amount > 1_000_000)
                return BadRequest("Превышен дневной лимит в 1 000 000 рублей");

            var expense = _mapper.Map<Expense>(dto);
            _context.Expenses.Add(expense);
            await _context.SaveChangesAsync();

            // Загружаем связанные данные для ответа
            await _context.Entry(expense).Reference(t => t.ExpenseItem).LoadAsync();
            await _context.Entry(expense.ExpenseItem).Reference(ei => ei.Category).LoadAsync();

            return CreatedAtAction(nameof(GetExpense), new { id = expense.Id }, _mapper.Map<ExpenseDto>(expense));
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ExpenseDto>> GetExpense(int id)
        {
            var expense = await _context.Expenses
                .Include(t => t.ExpenseItem)
                .ThenInclude(ei => ei.Category)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (expense == null) return NotFound();
            return Ok(_mapper.Map<ExpenseDto>(expense));
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateExpense(int id, UpdateExpenseDto dto)
        {
            var expense = await _context.Expenses
                .Include(t => t.ExpenseItem)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (expense == null) return NotFound();

            // Проверка на активность статьи при изменении 
            if (dto.ExpenseItemId!=0 && dto.ExpenseItemId != expense.ExpenseItemId)
            {
                if (!expense.ExpenseItem.IsActive)
                    return BadRequest("Нельзя изменить неактивную статью дохода");

                var newItem = await _context.ExpenseItems.FindAsync(dto.ExpenseItemId);
                if (newItem == null || !newItem.IsActive)
                    return BadRequest("Новая статья неактивна или не существует");
            }

            // Проверка лимита при изменении суммы
            if (dto.Amount != expense.Amount || dto.Date.Date != expense.Date.Date)
            {
                var dailySum = await _context.Expenses
                    .Where(t => t.Date.Date == dto.Date.Date && t.Id != id)
                    .SumAsync(t => t.Amount);

                if (dailySum + dto.Amount > 1_000_000)
                    return BadRequest("Превышен дневной лимит в 1 000 000 рублей.");
            }

            _mapper.Map(dto, expense);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteExpense(int id)
        {
            var expense = await _context.Expenses.FindAsync(id);
            if (expense == null) return NotFound();

            _context.Expenses.Remove(expense);
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}