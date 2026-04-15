using AutoMapper;
using FinancialReportsApp.DTOs;
using FinancialReportsApp.Models;

namespace FinancialReportsApp
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<Category, CategoryDto>();
            CreateMap<CreateCategoryDto, Category>();
            CreateMap<UpdateCategoryDto, Category>();

            CreateMap<ExpenseItem, ExpenseItemDto>()
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => src.Category.Name));
            CreateMap<CreateExpenseItemDto, ExpenseItem>();
            CreateMap<UpdateExpenseItemDto, ExpenseItem>();

            CreateMap<Expense, ExpenseDto>()
                .ForMember(dest => dest.ExpenseItemName, opt => opt.MapFrom(src => src.ExpenseItem.Name))
                .ForMember(dest => dest.CategoryName, opt => opt.MapFrom(src => src.ExpenseItem.Category.Name));
            CreateMap<CreateExpenseDto, Expense>();
            CreateMap<UpdateExpenseDto, Expense>();
        }
    }
}