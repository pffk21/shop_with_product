using AspShop.Data.Entities;
using AspShop.Services.Kdf;
using Microsoft.EntityFrameworkCore;

namespace AspShop.Data
{
    public class DataAccessor(DataContext dataContext, IKdfService kdfService)
    {
        private readonly DataContext _dataContext = dataContext;
        private readonly IKdfService _kdfService = kdfService;

        public UserAccess? Authenticate(string login, string password)
        {
            var userAccess = GetUserAccessByLogin(login);
            if (userAccess == null)
                return null;

            string dk = _kdfService.Dk(password, userAccess.Salt);
            if (dk != userAccess.Dk)
                return null;

            return userAccess;
        }

        public UserAccess? GetUserAccessByLogin(string login)
        {
            return _dataContext
                .UserAccesses
                .AsNoTracking()
                .Include(ua => ua.User)
                .Include(ua => ua.Role)
                .FirstOrDefault(ua => ua.Login == login);
        }

        public Product? GetProductBySlug(string slug)
        {
            var product = _dataContext
                .Products
                .AsNoTracking()
                .FirstOrDefault(p => (p.Slug == slug || p.Id.ToString() == slug) && p.DeletedAt == null);

            return product == null ? null : product with
            {
                ImageUrl = $"/Storage/Item/{product.ImageUrl ?? "no-image.jpg"}"
            };
        }

        public async Task<Product?> GetProductByIdAsync(Guid id)
        {
            return await _dataContext.Products
                .Include(p => p.Feedbacks)
                .FirstOrDefaultAsync(p => p.Id == id && p.DeletedAt == null);
        }

        public void AddProduct(Product product)
        {
            _dataContext.Products.Add(product);
            _dataContext.SaveChanges();
        }

        public ProductGroup? GetProductGroupBySlug(string slug)
        {
            var group = _dataContext
                .ProductGroups
                .Include(g => g.Products.Where(p => p.DeletedAt == null))
                .ThenInclude(p => p.Feedbacks)
                .AsNoTracking()
                .FirstOrDefault(g => g.Slug == slug && g.DeletedAt == null);

            return group == null ? null : group with
            {
                Products = group.Products
                    .Select(p => p with
                    {
                        ImageUrl = $"/Storage/Item/{p.ImageUrl ?? "no-image.jpg"}",
                        FeedbacksCount = p.Feedbacks.Count()
                    })
                    .ToList()
            };
        }

        public IEnumerable<ProductGroup> GetProductGroups()
        {
            return _dataContext
                .ProductGroups
                .Where(g => g.DeletedAt == null)
                .AsEnumerable();
        }

        public async Task AddFeedbackAsync(Feedback feedback)
        {
            _dataContext.Feedbacks.Add(feedback);
            await _dataContext.SaveChangesAsync();
        }

        public IEnumerable<Feedback> GetFeedbacksByProductId(Guid productId)
        {
            return _dataContext.Feedbacks
                .Where(f => f.ProductId == productId)
                .AsNoTracking()
                .AsEnumerable();
        }
    }
}
