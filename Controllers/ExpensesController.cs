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

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ExpenseDto>>> GetExpenses(
        [FromQuery] DateTime? date,
        [FromQuery] int? month,
        [FromQuery] int? year,
        [FromQuery] bool? categoryIsActive)
        {
            var query = _context.Expenses
                .Include(t => t.ExpenseItem)
                .ThenInclude(ei => ei.Category)
                .AsQueryable();

            // Фильтр по активности категории
            if (categoryIsActive.HasValue) 
            {
                query = query.Where(t => t.ExpenseItem.Category.IsActive == categoryIsActive.Value);
            }
            if (date.HasValue)
            {
                // Фильтр за конкретный день
                query = query.Where(t => t.Date.Date == date.Value.Date);
            }
            else if (month.HasValue && year.HasValue)
            {
                // Фильтр за месяц
                query = query.Where(t => t.Date.Month == month.Value && t.Date.Year == year.Value);
            }
            else if (year.HasValue)
            {
                // Фильтр за год
                query = query.Where(t => t.Date.Year == year.Value);
            }

            var expenses = await query.OrderByDescending(t => t.Date).ToListAsync();
            var dtos = _mapper.Map<IEnumerable<ExpenseDto>>(expenses);
            return Ok(dtos);
        }

        [HttpGet("Daily-Summary/{date}")]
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