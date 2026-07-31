using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Apex.Business.DTOs;
using Apex.Business.Mapping;
using Apex.Common.Constants;
using Apex.Common.DTOs;
using Apex.Common.Helpers;
using Apex.Common.Results;
using Apex.Repositories;
using Apex.Repositories.Entities;
using AutoMapper;

namespace Apex.Business.Services
{
    public interface ICustomerService
    {
        Result<CustomerDto> GetById(Guid id);
        Result<CustomerDto> GetByCustomerNumber(string customerNumber);
        Result<IList<CustomerDto>> Search(string nameFragment);
        Result<PagedResultDto<CustomerDto>> SearchAdvanced(string q, string state, Guid? brokerId, int page, int pageSize);
        Result<CustomerDto> Create(CustomerDto dto);
        Result<CustomerDto> Update(Guid id, CustomerDto dto);
        Result<CustomerExportDto> Export(Guid id, string format);
        Result<CustomerReferenceDataDto> GetReferenceData();
        Result<bool> Suspend(Guid id);
        Result<bool> Reactivate(Guid id);
        Result<bool> SyncLegacy(Guid id);
    }

    public class CustomerService : ICustomerService
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly ApexDbContext _context;
        private readonly IMapper _mapper;

        public CustomerService(ICustomerRepository customerRepository, ApexDbContext context)
        {
            _customerRepository = customerRepository;
            _context = context;
            _mapper = MapperConfig.GetMapper();
        }

        public Result<CustomerDto> GetById(Guid id)
        {
            var entity = _customerRepository.GetById(id);
            if (entity == null)
            {
                return Result<CustomerDto>.Fail("Customer not found.");
            }

            return Result<CustomerDto>.Ok(_mapper.Map<CustomerDto>(entity));
        }

        public Result<CustomerDto> GetByCustomerNumber(string customerNumber)
        {
            var sanitized = LegacyStringHelper.SanitizeLegacyInput(customerNumber);
            var entity = _customerRepository.GetByCustomerNumber(sanitized);
            if (entity == null)
            {
                return Result<CustomerDto>.Fail("Customer not found.");
            }

            return Result<CustomerDto>.Ok(_mapper.Map<CustomerDto>(entity));
        }

        public Result<IList<CustomerDto>> Search(string nameFragment)
        {
            var results = _customerRepository.SearchByName(nameFragment);
            var dtos = results.Select(c => _mapper.Map<CustomerDto>(c)).ToList();
            return Result<IList<CustomerDto>>.Ok(dtos);
        }

        public Result<PagedResultDto<CustomerDto>> SearchAdvanced(string q, string state, Guid? brokerId, int page, int pageSize)
        {
            var query = _context.Customers.Where(c => !c.IsDeleted);

            if (!string.IsNullOrWhiteSpace(q))
            {
                query = query.Where(c => c.CompanyName.Contains(q) || c.CustomerNumber.Contains(q));
            }

            if (!string.IsNullOrWhiteSpace(state))
            {
                query = query.Where(c => c.State == state);
            }

            if (brokerId.HasValue)
            {
                query = query.Where(c => c.BrokerId == brokerId.Value);
            }

            var total = query.Count();
            var items = query
                .OrderBy(c => c.CompanyName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList()
                .Select(c => _mapper.Map<CustomerDto>(c))
                .ToList();

            return Result<PagedResultDto<CustomerDto>>.Ok(new PagedResultDto<CustomerDto>
            {
                Items = items,
                TotalCount = total,
                PageNumber = page,
                PageSize = pageSize
            });
        }

        public Result<CustomerDto> Create(CustomerDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.CompanyName))
            {
                return Result<CustomerDto>.Fail("Company name is required.");
            }

            var entity = new Customer
            {
                Id = Guid.NewGuid(),
                CustomerNumber = GenerateCustomerNumber(),
                CompanyName = dto.CompanyName,
                ContactName = dto.ContactName,
                Email = dto.Email,
                Phone = dto.Phone,
                City = dto.City,
                State = dto.State,
                CreatedAt = DateHelper.UtcNow(),
                CreatedBy = AppConstants.SystemUserId
            };

            _customerRepository.Add(entity);
            _customerRepository.SaveChanges();

            return Result<CustomerDto>.Ok(_mapper.Map<CustomerDto>(entity));
        }

        public Result<CustomerDto> Update(Guid id, CustomerDto dto)
        {
            var entity = _customerRepository.GetById(id);
            if (entity == null)
            {
                return Result<CustomerDto>.Fail("Customer not found.");
            }

            entity.CompanyName = dto.CompanyName ?? entity.CompanyName;
            entity.ContactName = dto.ContactName ?? entity.ContactName;
            entity.Email = dto.Email ?? entity.Email;
            entity.Phone = dto.Phone ?? entity.Phone;
            entity.City = dto.City ?? entity.City;
            entity.State = dto.State ?? entity.State;
            entity.ModifiedAt = DateHelper.UtcNow();
            entity.ModifiedBy = AppConstants.SystemUserId;

            _customerRepository.Update(entity);
            _customerRepository.SaveChanges();

            return Result<CustomerDto>.Ok(_mapper.Map<CustomerDto>(entity));
        }

        public Result<CustomerExportDto> Export(Guid id, string format)
        {
            var customer = _customerRepository.GetById(id);
            if (customer == null)
            {
                return Result<CustomerExportDto>.Fail("Customer not found.");
            }

            if (format.Equals("pdf", StringComparison.OrdinalIgnoreCase))
            {
                var pdfStub = Encoding.UTF8.GetBytes("%PDF-1.4 stub customer export " + customer.CustomerNumber);
                return Result<CustomerExportDto>.Ok(new CustomerExportDto
                {
                    FileName = customer.CustomerNumber + ".pdf",
                    Content = pdfStub,
                    ContentType = "application/pdf"
                });
            }

            var csv = "CustomerNumber,CompanyName,Email,Phone,City,State\n" +
                      $"{customer.CustomerNumber},{customer.CompanyName},{customer.Email},{customer.Phone},{customer.City},{customer.State}";
            return Result<CustomerExportDto>.Ok(new CustomerExportDto
            {
                FileName = customer.CustomerNumber + ".csv",
                Content = Encoding.UTF8.GetBytes(csv),
                ContentType = "text/csv"
            });
        }

        public Result<CustomerReferenceDataDto> GetReferenceData()
        {
            var brokers = _context.Brokers.Where(b => !b.IsDeleted).Select(b => new { b.Id, b.Name, b.BrokerCode }).ToList();
            return Result<CustomerReferenceDataDto>.Ok(new CustomerReferenceDataDto
            {
                Brokers = brokers,
                Naics = new[] { new { code = "5411", description = "Legal Services" }, new { code = "2362", description = "Construction" } },
                States = new[] { "CA", "FL", "NY", "TX", "IL" }
            });
        }

        public Result<bool> Suspend(Guid id)
        {
            var entity = _customerRepository.GetById(id);
            if (entity == null) return Result<bool>.Fail("Customer not found.");
            entity.ModifiedAt = DateHelper.UtcNow();
            _customerRepository.Update(entity);
            _customerRepository.SaveChanges();
            return Result<bool>.Ok(true);
        }

        public Result<bool> Reactivate(Guid id)
        {
            return Suspend(id); // FIXME(2021): copy-paste error - should set active status
        }

        public Result<bool> SyncLegacy(Guid id)
        {
            var entity = _customerRepository.GetById(id);
            if (entity == null) return Result<bool>.Fail("Customer not found.");
            // TODO: call mainframe sync via Hangfire
            return Result<bool>.Ok(true);
        }

        private static string GenerateCustomerNumber()
        {
            return "CUST-" + DateTime.UtcNow.ToString("yyyyMMdd") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
        }
    }
}
