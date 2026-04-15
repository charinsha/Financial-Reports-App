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
    public class ExpenseItemsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;

        public ExpenseItemsController(AppDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        // GET: api/ExpenseItems
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ExpenseItemDto>>> GetExpenseItems()
        {
            var items = await _context.ExpenseItems
                .Include(ei => ei.Category)
                .ToListAsync();

            return Ok(_mapper.Map<IEnumerable<ExpenseItemDto>>(items));
        }

        // GET: api/ExpenseItems/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ExpenseItemDto>> GetExpenseItem(int id)
        {
            var item = await _context.ExpenseItems
                .Include(ei => ei.Category)
                .FirstOrDefaultAsync(ei => ei.Id == id);

            if (item == null)
                return NotFound();

            return Ok(_mapper.Map<ExpenseItemDto>(item));
        }

        // GET: api/ExpenseItems/active
        [HttpGet("active")]
        public async Task<ActionResult<IEnumerable<ExpenseItemDto>>> GetActiveExpenseItems()
        {
            var items = await _context.ExpenseItems
                .Include(ei => ei.Category)
                .Where(ei => ei.IsActive)
                .ToListAsync();

            return Ok(_mapper.Map<IEnumerable<ExpenseItemDto>>(items));
        }

        // POST: api/ExpenseItems
        [HttpPost]
        public async Task<ActionResult<ExpenseItemDto>> CreateExpenseItem(CreateExpenseItemDto dto)
        {
            // Проверка, что категория существует
            var category = await _context.Categories.FindAsync(dto.CategoryId);
            if (category == null)
                return BadRequest("Указанная категория не найдена");

            var item = _mapper.Map<ExpenseItem>(dto);
            _context.ExpenseItems.Add(item);
            await _context.SaveChangesAsync();

            // Загружаем категорию для ответа
            await _context.Entry(item).Reference(ei => ei.Category).LoadAsync();

            return CreatedAtAction(nameof(GetExpenseItem), new { id = item.Id }, _mapper.Map<ExpenseItemDto>(item));
        }

        // PUT: api/ExpenseItems/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateExpenseItem(int id, UpdateExpenseItemDto dto)
        {
            var item = await _context.ExpenseItems.FindAsync(id);
            if (item == null)
                return NotFound();

            // Проверка, что новая категория существует
            var category = await _context.Categories.FindAsync(dto.CategoryId);
            if (category == null)
                return BadRequest("Указанная категория не найдена");

            _mapper.Map(dto, item);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/ExpenseItems/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteExpenseItem(int id)
        {
            var item = await _context.ExpenseItems.FindAsync(id);
            if (item == null)
                return NotFound();

            // Проверка на связанные транзакции
            var hasExpenses = await _context.Expenses.AnyAsync(e => e.ExpenseItemId == id);
            if (hasExpenses)
                return BadRequest("Статью расхода нельзя удалить, пока с ней связаны транзакции");

            _context.ExpenseItems.Remove(item);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}