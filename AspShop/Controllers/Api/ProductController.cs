using AspShop.Data;
using AspShop.Data.Entities;
using AspShop.Models.Api;
using AspShop.Models.Rest;
using AspShop.Services.Storage;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AspShop.Models.Api
{
    [Route("api/product")]
    [ApiController]
    public class ProductController(
        IStorageService storageService,
        DataAccessor dataAccessor) : ControllerBase
    {
        private readonly IStorageService _storageService = storageService;
        private readonly DataAccessor _dataAccessor = dataAccessor;

        [HttpPost("feedback/{id}")]
        public async Task<RestResponse> AddFeedback(string id, int? rate, string? comment)
        {
            var restResponse = new RestResponse
            {
                Meta = new()
                {
                    Manipulations = ["POST"],
                    Cache = 0,
                    Service = "Shop API: product feedback",
                    DataType = "null",
                    Opt = {
                        { "id", id },
                        { "rate", rate ?? -1 },
                        { "comment", comment ?? "" }
                    },
                },
                Data = null
            };

            Guid? userId = null;

            if (HttpContext.User.Identity?.IsAuthenticated ?? false)
            {
                var userIdClaim = HttpContext.User.Claims
                    .FirstOrDefault(c => c.Type == ClaimTypes.PrimarySid);
                if (userIdClaim != null)
                {
                    userId = Guid.Parse(userIdClaim.Value);
                }
            }

            var product = _dataAccessor.GetProductBySlug(id);
            if (product == null)
            {
                restResponse.Status = RestStatus.Status404;
                return restResponse;
            }

            var feedback = new Feedback
            {
                Id = Guid.NewGuid(),
                ProductId = product.Id,
                UserId = userId,
                Rate = rate,
                Comment = comment,
                CreatedAt = DateTime.UtcNow
            };

            await _dataAccessor.AddFeedbackAsync(feedback);

            restResponse.Status = RestStatus.Status200;
            return restResponse;
        }

        [HttpPost]
        public object AddProduct(ApiProductFormModel model)
        {
            #region Валідація моделі
            if (!ModelState.IsValid)
            {
                return new
                {
                    status = "Validation failed",
                    errors = ModelState
                        .Where(e => e.Value?.Errors.Count > 0)
                        .ToDictionary(
                            e => e.Key,
                            e => e.Value!.Errors.Select(er => er.ErrorMessage).ToArray()
                        ),
                    code = 400
                };
            }

            if (!Guid.TryParse(model.GroupId, out Guid groupGuid))
            {
                return new { status = "Invalid GroupId", code = 400 };
            }
            #endregion

            var product = new Product
            {
                Id = Guid.NewGuid(),
                GroupId = groupGuid,
                Name = model.Name,
                Description = model.Description,
                Slug = model.Slug,
                ImageUrl = model.Image == null ? null : _storageService.Save(model.Image),
                Price = model.Price,
                Stock = model.Stock
            };

            try
            {
                _dataAccessor.AddProduct(product); 
                return new { status = "OK", code = 200 };
            }
            catch (Exception ex)
            {
                return new { status = ex.Message, code = 500 };
            }
        }
    }
}
