using Microsoft.EntityFrameworkCore;
using SaraAgro.Api.Data;
using SaraAgro.Api.DTOs.Customer;
using SaraAgro.Api.DTOs.Common;
using SaraAgro.Api.Interfaces.Customer;
using CustomerModel = SaraAgro.Api.Models.Customer;

namespace SaraAgro.Api.Services.Customer;

public class CustomerService : ICustomerService
{
    private readonly SaraAgroDbContext _dbContext;

    public CustomerService(SaraAgroDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // =========================================================
    // UPDATE CUSTOMER STATUS
    // =========================================================

    public async Task<bool> UpdateCustomerStatusAsync(
        int clientId,
        int customerId,
        UpdateCustomerStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var customer = await _dbContext.Customers
            .FirstOrDefaultAsync(
                x => x.Id == customerId &&
                     x.ClientId == clientId,
                cancellationToken);

        if (customer == null)
        {
            return false;
        }

        customer.IsActive = request.IsActive;
        customer.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }


    // =========================================================
    // CUSTOMER ACCOUNT SUMMARY
    // =========================================================

    public async Task<CustomerAccountSummaryResponse?> GetCustomerAccountSummaryAsync(
        int clientId,
        int customerId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default)
    {
        var from = fromDate.Date;
        var to = toDate.Date;

        if (to < from)
        {
            throw new ArgumentException(
                "To date cannot be earlier than from date.");
        }

        // -----------------------------------------------------
        // Get customer with Rate Group
        // -----------------------------------------------------

        var customer = await _dbContext.Customers
            .AsNoTracking()
            .Include(x => x.RateGroup)
            .FirstOrDefaultAsync(
                x => x.Id == customerId &&
                     x.ClientId == clientId,
                cancellationToken);

        if (customer == null)
        {
            return null;
        }

        // -----------------------------------------------------
        // Aggregate in SQL instead of loading every historical
        // distribution into application memory.
        // Use an exclusive upper bound so all times on ToDate
        // are included if the database stores a time component.
        // -----------------------------------------------------

        var toExclusive = to.AddDays(1);

        var totals = await _dbContext.MilkDistributions
            .AsNoTracking()
            .Where(x =>
                x.ClientId == clientId &&
                x.CustomerId == customerId &&
                x.DistributionDate >= from &&
                x.DistributionDate < toExclusive)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                MorningQuantity = g
                    .Where(x => x.Session == "M")
                    .Sum(x => (decimal?)x.Quantity) ?? 0m,
                EveningQuantity = g
                    .Where(x => x.Session == "E")
                    .Sum(x => (decimal?)x.Quantity) ?? 0m,
                TotalAmount = g
                    .Sum(x => (decimal?)x.Amount) ?? 0m
            })
            .FirstOrDefaultAsync(cancellationToken);

        var morningQuantity = totals?.MorningQuantity ?? 0m;
        var eveningQuantity = totals?.EveningQuantity ?? 0m;
        var totalQuantity = morningQuantity + eveningQuantity;
        var totalAmount = totals?.TotalAmount ?? 0m;

        return new CustomerAccountSummaryResponse
        {
            CustomerId = customer.Id,

            CustomerCode = customer.CustomerCode,

            CustomerName = customer.FullName,

            RateGroupId = customer.RateGroupId,

            RateGroupName =
                customer.RateGroup?.Name ?? string.Empty,

            FromDate = from,

            ToDate = to,

            MorningQuantity = morningQuantity,

            EveningQuantity = eveningQuantity,

            TotalQuantity = totalQuantity,

            TotalAmount = totalAmount
        };
    }


    // =========================================================
    // GET CUSTOMER BY ID
    // =========================================================

    public async Task<CustomerResponse?> GetCustomerByIdAsync(
        int clientId,
        int customerId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Customers
            .AsNoTracking()
            .Where(x =>
                x.Id == customerId &&
                x.ClientId == clientId)
            .Select(x => new CustomerResponse
            {
                Id = x.Id,

                ClientId = x.ClientId,

                RateGroupId = x.RateGroupId,

                RateGroupName =
                    x.RateGroup != null
                        ? x.RateGroup.Name
                        : string.Empty,

                CustomerCode = x.CustomerCode,

                FullName = x.FullName,

                MobileNumber = x.MobileNumber,

                Address = x.Address,

                IsActive = x.IsActive
            })
            .FirstOrDefaultAsync(cancellationToken);
    }


    // =========================================================
    // GET ALL CUSTOMERS
    // =========================================================

    public async Task<List<CustomerResponse>> GetCustomersAsync(
        int clientId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Customers
            .AsNoTracking()
            .Where(x => x.ClientId == clientId)
            .OrderBy(x => x.CustomerCode)
            .Select(x => new CustomerResponse
            {
                Id = x.Id,

                ClientId = x.ClientId,

                RateGroupId = x.RateGroupId,

                RateGroupName =
                    x.RateGroup != null
                        ? x.RateGroup.Name
                        : string.Empty,

                CustomerCode = x.CustomerCode,

                FullName = x.FullName,

                MobileNumber = x.MobileNumber,

                Address = x.Address,

                IsActive = x.IsActive
            })
            .ToListAsync(cancellationToken);
    }


    // =========================================================
    // PAGED CUSTOMER SEARCH
    // =========================================================

    public async Task<PagedResponse<CustomerResponse>> GetCustomersPageAsync(
        int clientId,
        string? search,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Clamp(pageNumber, 1, 1_000_000);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _dbContext.Customers
            .AsNoTracking()
            .Where(x => x.ClientId == clientId);

        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            var pattern = $"%{term}%";
            query = query.Where(x =>
                EF.Functions.Like(x.FullName, pattern) ||
                EF.Functions.Like(x.CustomerCode, pattern) ||
                (x.MobileNumber != null &&
                 EF.Functions.Like(x.MobileNumber, pattern)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(x => x.CustomerCode)
            .ThenBy(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new CustomerResponse
            {
                Id = x.Id,
                ClientId = x.ClientId,
                RateGroupId = x.RateGroupId,
                RateGroupName = x.RateGroup != null
                    ? x.RateGroup.Name
                    : string.Empty,
                CustomerCode = x.CustomerCode,
                FullName = x.FullName,
                MobileNumber = x.MobileNumber,
                Address = x.Address,
                IsActive = x.IsActive
            })
            .ToListAsync(cancellationToken);

        return new PagedResponse<CustomerResponse>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        };
    }


    // =========================================================
    // UPDATE CUSTOMER
    // =========================================================

    public async Task<bool> UpdateCustomerAsync(
        int clientId,
        int customerId,
        UpdateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        // -----------------------------------------------------
        // 1. Find customer
        // -----------------------------------------------------

        var customer = await _dbContext.Customers
            .FirstOrDefaultAsync(
                x => x.Id == customerId &&
                     x.ClientId == clientId,
                cancellationToken);

        if (customer == null)
        {
            return false;
        }

        // -----------------------------------------------------
        // 2. Validate Rate Group
        // -----------------------------------------------------

        var rateGroupExists = await _dbContext.RateGroups
            .AnyAsync(
                x => x.Id == request.RateGroupId &&
                     x.ClientId == clientId &&
                     x.IsActive,
                cancellationToken);

        if (!rateGroupExists)
        {
            throw new InvalidOperationException(
                "Invalid rate group for this client.");
        }

        // -----------------------------------------------------
        // 3. Check duplicate mobile number
        // -----------------------------------------------------

        var mobileNumber = string.IsNullOrWhiteSpace(request.MobileNumber)
            ? null
            : request.MobileNumber.Trim();

        if (mobileNumber != null)
        {
            var mobileExists = await _dbContext.Customers
                .AnyAsync(
                    x => x.ClientId == clientId &&
                         x.MobileNumber == mobileNumber &&
                         x.Id != customerId,
                    cancellationToken);

            if (mobileExists)
            {
                throw new InvalidOperationException(
                    "Mobile number already exists for another customer.");
            }
        }

        // -----------------------------------------------------
        // 4. Update customer
        // -----------------------------------------------------

        customer.RateGroupId = request.RateGroupId;

        customer.FullName =
            request.FullName.Trim();

        customer.MobileNumber =
            mobileNumber;

        customer.Address =
            request.Address?.Trim() ?? string.Empty;

        customer.IsActive =
            request.IsActive;

        customer.UpdatedAt =
            DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }


    // =========================================================
    // CREATE CUSTOMER
    // =========================================================

    public async Task<int> CreateCustomerAsync(
        int clientId,
        CreateCustomerRequest request,
        CancellationToken cancellationToken = default)
    {
        var customerCode =
            request.CustomerCode.Trim();

        var fullName =
            request.FullName.Trim();

        var mobileNumber = string.IsNullOrWhiteSpace(request.MobileNumber)
            ? null
            : request.MobileNumber.Trim();

        // -----------------------------------------------------
        // 1. Verify Client
        // -----------------------------------------------------

        var clientExists = await _dbContext.Clients
            .AnyAsync(
                x => x.Id == clientId &&
                     x.IsActive,
                cancellationToken);

        if (!clientExists)
        {
            throw new InvalidOperationException(
                "Invalid or inactive client.");
        }

        // -----------------------------------------------------
        // 2. Verify Rate Group
        // -----------------------------------------------------

        var rateGroupExists = await _dbContext.RateGroups
            .AnyAsync(
                x => x.Id == request.RateGroupId &&
                     x.ClientId == clientId &&
                     x.IsActive,
                cancellationToken);

        if (!rateGroupExists)
        {
            throw new InvalidOperationException(
                "Invalid rate group for this client.");
        }

        // -----------------------------------------------------
        // 3. Check duplicate Customer Code
        // -----------------------------------------------------

        var customerCodeExists = await _dbContext.Customers
            .AnyAsync(
                x => x.ClientId == clientId &&
                     x.CustomerCode == customerCode,
                cancellationToken);

        if (customerCodeExists)
        {
            throw new InvalidOperationException(
                "Customer code already exists for this client.");
        }

        // -----------------------------------------------------
        // 4. Check duplicate Mobile Number
        // -----------------------------------------------------

        if (mobileNumber != null)
        {
            var mobileExists = await _dbContext.Customers
                .AnyAsync(
                    x => x.ClientId == clientId &&
                         x.MobileNumber == mobileNumber,
                    cancellationToken);

            if (mobileExists)
            {
                throw new InvalidOperationException(
                    "Mobile number already exists for this client.");
            }
        }

        // -----------------------------------------------------
        // 5. Create Customer
        // -----------------------------------------------------

        var customer = new CustomerModel
        {
            ClientId = clientId,

            RateGroupId =
                request.RateGroupId,

            CustomerCode =
                customerCode,

            FullName =
                fullName,

            MobileNumber =
                mobileNumber,

            Address =
                request.Address?.Trim() ?? string.Empty,

            IsActive = true,

            CreatedAt =
                DateTime.UtcNow
        };

        _dbContext.Customers.Add(customer);

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return customer.Id;
    }
}