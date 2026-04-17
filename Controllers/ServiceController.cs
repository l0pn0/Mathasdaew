using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using MatheeBookingSystem.Data;
using MatheeBookingSystem.Helpers;

namespace MatheeBookingSystem.Controllers;

public class ServiceFilterOptions
{
    public int CurrentPage { get; set; } = 1;
    public int PageSize { get; set; } = 3;
    public string SearchText { get; set; } = string.Empty;
    public int? CollectionId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public bool SortDescending { get; set; }
}

public class ServiceListItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
    public string ImagePath { get; set; } = string.Empty;
    public DateTime LastModifiedAt { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string CollectionName { get; set; } = string.Empty;
    public string MasterName { get; set; } = string.Empty;
}

public class ServiceQueryResult
{
    public List<ServiceListItem> Items { get; set; } = new();
    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
}

public class MasterOption
{
    public int Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;
}

public class ServiceController
{
    private readonly AppDbContext dbContext;
    private const decimal maxPriceValue = 9999999999.99m; // numeric(12,2)

    public ServiceController(AppDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public ServiceQueryResult GetServices(ServiceFilterOptions options)
    {
        var query = dbContext.Services
            .Include(x => x.Collection)
            .Include(x => x.Category)
            .Include(x => x.ServiceMasters)
             .ThenInclude(x => x.Master!)
            .ThenInclude(x => x.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(options.SearchText))
        {
            var search = options.SearchText.Trim().ToLower();
            query = query.Where(x => x.Name != null && x.Name.ToLower().Contains(search));
        }

        if (options.CollectionId.HasValue && options.CollectionId.Value > 0)
        {
            query = query.Where(x => x.CollectionId == options.CollectionId.Value);
        }

        if (!string.IsNullOrWhiteSpace(options.CategoryName))
        {
            query = query.Where(x => x.Category != null && x.Category.Name == options.CategoryName);
        }

        query = options.SortDescending ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name);

        var totalCount = query.Count();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)options.PageSize));
        var currentPage = Math.Clamp(options.CurrentPage, 1, totalPages);

        var services = query
            .Skip((currentPage - 1) * options.PageSize)
            .Take(options.PageSize)
            .ToList()
            .Select(x => new ServiceListItem
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                Price = x.Price,
                DurationMinutes = x.DurationMinutes,
                ImagePath = x.ImagePath,
                LastModifiedAt = x.LastModifiedAt,
                CategoryName = x.Category?.Name ?? "-",
                CollectionName = x.Collection?.Name ?? "-",
                MasterName = x.ServiceMasters.Count == 0
                    ? "Мастер не назначен"
                    : string.Join(", ", x.ServiceMasters.Select(sm => sm.Master?.User?.FullName ?? "-"))
            })
            .ToList();

        return new ServiceQueryResult
        {
            Items = services,
            CurrentPage = currentPage,
            TotalPages = totalPages,
            TotalCount = totalCount
        };
    }

    public List<Collection> GetCollections()
    {
        return dbContext.Collections.OrderBy(x => x.Name).ToList();
    }

    public List<ServiceCategory> GetCategories()
    {
        return dbContext.ServiceCategories.OrderBy(x => x.Name).ToList();
    }

    public List<MasterOption> GetMasterOptions()
    {
        return dbContext.Masters
            .Include(x => x.User)
            .OrderBy(x => x.User!.FullName)
            .Select(x => new MasterOption
            {
                Id = x.Id,
                DisplayName = $"{x.User!.FullName} ({x.Specialty})"
            })
            .ToList();
    }

    public Service? GetServiceById(int serviceId)
    {
        return dbContext.Services
            .Include(x => x.ServiceMasters)
            .FirstOrDefault(x => x.Id == serviceId);
    }

    public int? GetPrimaryMasterId(int serviceId)
    {
        return dbContext.ServiceMasters
            .Where(x => x.ServiceId == serviceId)
            .Select(x => (int?)x.MasterId)
            .FirstOrDefault();
    }

    public (bool success, string message) AddService(Service service, int? masterId)
    {
        var validation = ValidateServiceForSave(service, masterId);
        if (!validation.success)
        {
            return validation;
        }

        service.LastModifiedAt = EnsureUtc(DateTimeHelper.GetCurrentEditDateTime());

        try
        {
            dbContext.Services.Add(service);
            dbContext.SaveChanges();
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось добавить услугу: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось добавить услугу: {ex.Message}");
        }

        if (masterId.HasValue)
        {
            LinkServiceToMaster(service.Id, masterId.Value);
        }

        return (true, "Услуга добавлена.");
    }

    public (bool success, string message) UpdateService(Service service, int? masterId)
    {
        var validation = ValidateServiceForSave(service, masterId);
        if (!validation.success)
        {
            return validation;
        }

        var existing = dbContext.Services.Include(x => x.ServiceMasters).FirstOrDefault(x => x.Id == service.Id);
        if (existing is null)
        {
            return (false, "Услуга не найдена.");
        }

        existing.Name = service.Name;
        existing.Description = service.Description;
        existing.Price = service.Price;
        existing.DurationMinutes = service.DurationMinutes;
        existing.CategoryId = service.CategoryId;
        existing.CollectionId = service.CollectionId;
        existing.ImagePath = service.ImagePath;
        existing.LastModifiedAt = EnsureUtc(DateTimeHelper.GetCurrentEditDateTime());

        if (masterId.HasValue)
        {
            var currentRelation = existing.ServiceMasters.FirstOrDefault();
            if (currentRelation is null)
            {
                dbContext.ServiceMasters.Add(new ServiceMaster { ServiceId = existing.Id, MasterId = masterId.Value });
            }
            else
            {
                currentRelation.MasterId = masterId.Value;
            }
        }

        try
        {
            dbContext.SaveChanges();
            return (true, "Услуга обновлена.");
        }
        catch (DbUpdateException dbEx)
        {
            var details = dbEx.InnerException?.Message ?? dbEx.Message;
            return (false, $"Не удалось обновить услугу: {details}");
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось обновить услугу: {ex.Message}");
        }
    }

    public void LinkServiceToMaster(int serviceId, int masterId)
    {
        var exists = dbContext.ServiceMasters.Any(x => x.ServiceId == serviceId && x.MasterId == masterId);
        if (!exists)
        {
            dbContext.ServiceMasters.Add(new ServiceMaster
            {
                ServiceId = serviceId,
                MasterId = masterId
            });
            dbContext.SaveChanges();
        }
    }

    private (bool success, string message) ValidateServiceForSave(Service service, int? masterId)
    {
        service.Name = (service.Name ?? string.Empty).Trim();
        service.Description = (service.Description ?? string.Empty).Trim();
        service.ImagePath = (service.ImagePath ?? string.Empty).Trim();
        service.Price = decimal.Round(service.Price, 2, MidpointRounding.AwayFromZero);

        if (string.IsNullOrWhiteSpace(service.Name))
        {
            return (false, "Название услуги обязательно.");
        }

        if (service.Name.Length > 150)
        {
            return (false, "Название слишком длинное (максимум 150 символов).");
        }

        if (service.Description.Length > 2000)
        {
            return (false, "Описание слишком длинное (максимум 2000 символов).");
        }

        if (service.ImagePath.Length > 500)
        {
            return (false, "Путь к изображению слишком длинный (максимум 500 символов).");
        }

        if (service.Price <= 0)
        {
            return (false, "Цена должна быть больше нуля.");
        }

        if (service.Price > maxPriceValue)
        {
            return (false, $"Цена слишком большая (максимум {maxPriceValue:F2}).");
        }

        if (service.DurationMinutes <= 0)
        {
            return (false, "Длительность должна быть больше нуля.");
        }

        if (!dbContext.ServiceCategories.Any(x => x.Id == service.CategoryId))
        {
            return (false, "Выбранная категория не найдена.");
        }

        if (!dbContext.Collections.Any(x => x.Id == service.CollectionId))
        {
            return (false, "Выбранная коллекция не найдена.");
        }

        if (masterId.HasValue && !dbContext.Masters.Any(x => x.Id == masterId.Value))
        {
            return (false, "Выбранный мастер не найден.");
        }

        return (true, string.Empty);
    }

    private static DateTime EnsureUtc(DateTime value)
    {
        if (value.Kind == DateTimeKind.Utc)
        {
            return value;
        }

        if (value.Kind == DateTimeKind.Local)
        {
            return value.ToUniversalTime();
        }

        return DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }
}



