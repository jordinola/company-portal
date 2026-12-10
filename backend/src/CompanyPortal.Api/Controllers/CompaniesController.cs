using System.ComponentModel.DataAnnotations;
using CompanyPortal.Application.Companies;
using Microsoft.AspNetCore.Mvc;

namespace CompanyPortal.Api.Controllers;

[ApiController]
[Route("api/companies")]
public class CompaniesController(ICompanyService companyService) : ControllerBase
{
    private const int MaxQueryLength = 100;

    [HttpGet(Name = "ListCompanies")]
    [ProducesResponseType<CompanyListResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<CompanyListResponse>> List(
        [FromQuery, StringLength(MaxQueryLength)] string? name,
        [FromQuery, StringLength(MaxQueryLength)] string? domain,
        [FromQuery, StringLength(MaxQueryLength)] string? search,
        [FromQuery] CompanySortField? sortBy,
        [FromQuery] SortDirection sortDirection = SortDirection.Asc,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, CompanyQuery.MaxPageSize)] int pageSize = CompanyQuery.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var query = new CompanyQuery(name, domain, search, sortBy, sortDirection, page, pageSize);

        return Ok(await companyService.ListAsync(query, cancellationToken));
    }

    [HttpGet("{id}", Name = "GetCompany")]
    [ProducesResponseType<CompanyResponse>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<ActionResult<CompanyResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var company = await companyService.GetByIdAsync(id, cancellationToken);

        return company is null ? CompanyNotFound(id) : Ok(company);
    }

    [HttpDelete("{id}", Name = "DeleteCompany")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await companyService.DeleteAsync(id, cancellationToken) ? NoContent() : CompanyNotFound(id);

    [HttpPost(Name = "CreateCompany")]
    [Consumes("application/json")]
    [ProducesResponseType<CompanyResponse>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult<CompanyResponse>> Create(
        CreateCompanyRequest request, CancellationToken cancellationToken)
    {
        var result = await companyService.CreateAsync(request, cancellationToken);

        if (result.IsSuccess)
        {
            return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
        }

        foreach (var (field, messages) in result.Errors)
        {
            foreach (var message in messages)
            {
                ModelState.AddModelError(field, message);
            }
        }

        return ValidationProblem(ModelState);
    }

    private ObjectResult CompanyNotFound(Guid id) =>
        Problem(statusCode: StatusCodes.Status404NotFound, detail: $"No company has the id '{id}'.");
}
