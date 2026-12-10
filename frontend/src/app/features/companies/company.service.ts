import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { createCompany } from '../../core/api/fn/companies/create-company';
import { deleteCompany } from '../../core/api/fn/companies/delete-company';
import { listCompanies } from '../../core/api/fn/companies/list-companies';
import { CompanyListResponse } from '../../core/api/models/company-list-response';
import { CompanyResponse } from '../../core/api/models/company-response';
import { CompanySortField } from '../../core/api/models/company-sort-field';
import { CreateCompanyRequest } from '../../core/api/models/create-company-request';
import { SortDirection } from '../../core/api/models/sort-direction';
import { ValidationProblemDetails } from '../../core/api/models/validation-problem-details';

export type {
  CompanyListResponse,
  CompanyResponse,
  CompanySortField,
  CreateCompanyRequest,
  SortDirection,
};

export const PAGE_SIZE = 10;

export interface CompanyListQuery {
  search: string;
  sortBy: CompanySortField | null;
  sortDirection: SortDirection;
  page: number;
}

// The API is served from the same origin, under /api.
const ROOT_URL = '';

/** The only code that talks to the generated API client. */
@Injectable({ providedIn: 'root' })
export class CompanyService {
  private readonly http = inject(HttpClient);

  list({ search, sortBy, sortDirection, page }: CompanyListQuery): Observable<CompanyListResponse> {
    return listCompanies(this.http, ROOT_URL, {
      search: search || undefined,
      sortBy: sortBy ?? undefined,
      sortDirection: sortBy ? sortDirection : undefined,
      page,
      pageSize: PAGE_SIZE,
    }).pipe(map((response) => response.body));
  }

  create(request: CreateCompanyRequest): Observable<CompanyResponse> {
    return createCompany(this.http, ROOT_URL, { body: request }).pipe(
      map((response) => response.body),
    );
  }

  delete(id: string): Observable<void> {
    return deleteCompany(this.http, ROOT_URL, { id }).pipe(map(() => undefined));
  }
}

/** The per-field messages of a 400 response, or null for any other failure. */
export function fieldErrors(error: unknown): Record<string, string[]> | null {
  if (!(error instanceof HttpErrorResponse) || error.status !== 400) {
    return null;
  }

  const problem = error.error as ValidationProblemDetails | null;
  return problem?.errors ?? null;
}
