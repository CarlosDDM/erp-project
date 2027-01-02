using Amazon.Runtime;
using Amazon.S3;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Erp.Application.Commands.Receipts;
using Erp.Application.Interfaces;
using Erp.Application.Queries.Receipts;
using Erp.Application.Services;
using Erp.Domain.Interfaces;
using Erp.Infra.Data.Context;
using Erp.Infra.Data.Repositories;
using Erp.Infra.Data.Security;
using Erp.Infra.Data.Storage;

namespace Erp.Infra.Ioc;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        //DbContext
        services.AddDbContext<ErpDbContext>(opt =>
        {
            opt.UseNpgsql(configuration.GetConnectionString("DefaultConnection"),
                sqlOpt => sqlOpt.MigrationsAssembly(typeof(ErpDbContext).Assembly.FullName));
        });


        services.AddSingleton<IAmazonS3>(sp =>
        {
            var s3Config = new AmazonS3Config
            {
                ServiceURL = configuration["AWS:S3:ServiceURL"],
                ForcePathStyle = false,
                AuthenticationRegion = configuration["AWS:S3:Region"],
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
            };

            return new AmazonS3Client(
                configuration["AWS:S3:AccessKey"],
                configuration["AWS:S3:SecretKey"],
                s3Config);
        });

        services.AddSingleton(new StoreCalendar(configuration["Store:TimeZone"]));
        services.AddSingleton<IBrazilianUtils, BrazilianUtilsService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductPackagingRepository, ProductPackagingRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductBlockRepository, ProductBlockRepository>();
        services.AddScoped<IPricingRepository, PricingRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<ISellingPriceRepository, SellingPriceRepository>();
        services.AddScoped<ISupplierRepository, SupplierRepository>();
        services.AddScoped<IStockRepository, StockRepository>();
        services.AddScoped<ISupplierPurchasingRepository, SupplierPurchasingRepository>();
        services.AddScoped<IStockTransferRepository, StockTransferRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IDevolutionRepository, DevolutionRepository>();
        services.AddScoped<ICashSessionRepository, CashSessionRepository>();
        services.AddScoped<ISystemOptionsRepository, SystemOptionsRepository>();
        services.AddScoped<ISalesChannelRepository, SalesChannelRepository>();
        services.AddScoped<IInboundOrderRepository, InboundOrderRepository>();
        services.AddScoped<IGoodsReceiptRepository, GoodsReceiptRepository>();
        services.AddScoped<IStockLedger, StockLedger>();
        services.AddScoped<ReceiptReader>();
        services.AddScoped<ReceiptActions>();
        services.AddScoped<IStorageService, S3StorageService>();


        return services;
    }
}
