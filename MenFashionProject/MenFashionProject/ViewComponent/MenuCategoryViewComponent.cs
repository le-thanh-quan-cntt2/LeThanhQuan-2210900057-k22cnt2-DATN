using Microsoft.AspNetCore.Mvc;
using MenFashionProject.Models;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System.Linq;

namespace MenFashionProject.ViewComponents
{
    public class MenuCategoryViewComponent : ViewComponent
    {
        private readonly MenFashionContext _context;

        public MenuCategoryViewComponent(MenFashionContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // Lấy danh mục cha (ParentId == null) và kèm theo các danh mục con của chúng
            var categories = await _context.Categories
                .Where(c => c.ParentId == null)
                .OrderBy(c => c.CategoryName)
                .ToListAsync();

            // Truyền thêm danh mục con vào ViewBag để View xử lý chia cột
            ViewBag.AllCategories = await _context.Categories.Where(c => c.ParentId != null).ToListAsync();

            return View(categories);
        }
    }
}