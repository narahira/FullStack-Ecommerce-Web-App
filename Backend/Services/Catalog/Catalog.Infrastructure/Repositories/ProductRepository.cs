using Catalog.Core.Entities;
using Catalog.Core.Repositories;
using Catalog.Core.Specs;
using Catalog.Infrastructure.Data;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Catalog.Infrastructure.Repositories
{
    public class ProductRepository : IProductRepository, IBrandRepository, ITypesRepository
    {
        public ICatalogContext _catalogContext;
        public ProductRepository(ICatalogContext catalogContext)
        {
            _catalogContext = catalogContext;
        }

        async Task<Product> IProductRepository.CreateProduct(Product product)
        {
            await _catalogContext.Products.InsertOneAsync(product);
            return product;
        }
        async Task<Product> IProductRepository.GetProductById(string id)
        {
            return await _catalogContext.Products.Find(c=>c.Id == id).FirstOrDefaultAsync();
        }

        async Task<IEnumerable<Product>> IProductRepository.GetProductByName(string name)
        {
           return await _catalogContext.Products.Find(p=>p.Name.ToLower() == name.ToLower()).ToListAsync();
        }

        async Task<bool> IProductRepository.UpdateProduct(Product product)
        {
            var updatedProduct = await _catalogContext.Products.ReplaceOneAsync(p => p.Id == product.Id, product);
            return updatedProduct.IsAcknowledged && updatedProduct.ModifiedCount > 0;
        }
        async Task<bool> IProductRepository.DeleteProduct(string id)
        {
            var deletedProduct = await _catalogContext.Products.DeleteOneAsync(p=>p.Id == id);
            return deletedProduct.IsAcknowledged && deletedProduct.DeletedCount > 0;
        }
        async Task<IEnumerable<Product>> IProductRepository.GetProductByBrand(string brandName)
        {
            return await _catalogContext.Products.Find(p => p.Brands.Name.ToLower() == brandName.ToLower()).ToListAsync();
        }

        async Task<IEnumerable<ProductBrand>> IBrandRepository.GetAllBrands()
        {
            return await _catalogContext.Brands.Find(b=> true).ToListAsync();
        }

        async Task<Pagination<Product>> IProductRepository.GetAllProducts(CatalogSpecParams catalogSpecParams)
        {
            var builder = Builders<Product>.Filter;
            var filter = builder.Empty;
            if (!string.IsNullOrEmpty(catalogSpecParams.Search))
            {
                filter = filter & builder.Where(p => p.Name.ToLower().Contains(catalogSpecParams.Search.ToLower()));
            }
            if (!string.IsNullOrEmpty(catalogSpecParams.BrandId))
            {
                var brandFilter = builder.Eq(p => p.Brands.Id, catalogSpecParams.BrandId);
                filter &= brandFilter;
            }
            if (!string.IsNullOrEmpty(catalogSpecParams.TypeId))
            {
                var typeFilter = builder.Eq(p => p.Types.Id, catalogSpecParams.TypeId);
                filter &= typeFilter;
            }
            var totalItems = await _catalogContext.Products.CountDocumentsAsync(filter);

            var data = await DataFilter(catalogSpecParams, filter);
            //var data = await _catalogContext.Products.Find(filter).Skip((catalogSpecParams.PageIndex - 1) * catalogSpecParams.PageSize)
            //    .Limit(catalogSpecParams.PageSize).ToListAsync();

            return new Pagination<Product>(
                catalogSpecParams.PageSize, catalogSpecParams.PageIndex, (int)totalItems, data);
        }

        async Task<IEnumerable<ProductType>> ITypesRepository.GetAllTypes()
        {
            return await _catalogContext.Types.Find(c=> true).ToListAsync();
        }

        private async Task<IReadOnlyList<Product>> DataFilter(CatalogSpecParams catalogSpecParams, FilterDefinition<Product> filter)
        {
            var sortDefn = Builders<Product>.Sort.Ascending("Name"); //Default
            if (!string.IsNullOrEmpty(catalogSpecParams.Sort))
            {
                switch (catalogSpecParams.Sort)
                {
                    case "priceAsc":
                        sortDefn = Builders<Product>.Sort.Ascending(p => p.Price);
                        break;
                    case "priceDesc":
                        sortDefn = Builders<Product>.Sort.Descending(p => p.Price);
                        break;
                    default:
                        sortDefn = Builders<Product>.Sort.Ascending(p => p.Name);
                        break;

                }
            }
            return await _catalogContext.Products.Find(filter).Sort(sortDefn).Skip(catalogSpecParams?.PageSize * (catalogSpecParams?.PageIndex - 1))
                .Limit(catalogSpecParams.PageSize).ToListAsync();
        }
    }
}
