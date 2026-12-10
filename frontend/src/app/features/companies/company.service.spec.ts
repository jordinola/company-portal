import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CompanyResponse, CompanyService, fieldErrors } from './company.service';

const acme: CompanyResponse = {
  id: 'abc',
  name: 'Acme',
  websiteUrl: 'https://acme.com',
  domain: 'acme.com',
  createdAt: '2026-12-10T12:00:00Z',
};

describe('CompanyService', () => {
  let service: CompanyService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CompanyService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('list sends only the parameters that are set', () => {
    service.list({ search: '', sortBy: null, sortDirection: 'asc', page: 1 }).subscribe();

    const { request } = http.expectOne((r) => r.url === '/api/companies');
    expect(request.params.keys().sort()).toEqual(['page', 'pageSize']);
    expect(request.params.get('page')).toBe('1');
    expect(request.params.get('pageSize')).toBe('10');
  });

  it('list sends search and sort', () => {
    service.list({ search: 'acme', sortBy: 'name', sortDirection: 'desc', page: 2 }).subscribe();

    const { request } = http.expectOne((r) => r.url === '/api/companies');
    expect(request.params.get('search')).toBe('acme');
    expect(request.params.get('sortBy')).toBe('name');
    expect(request.params.get('sortDirection')).toBe('desc');
    expect(request.params.get('page')).toBe('2');
    expect(request.params.get('pageSize')).toBe('10');
  });

  it('create posts the body and returns the company', () => {
    let created: CompanyResponse | undefined;
    service
      .create({ name: 'Acme', websiteUrl: 'https://acme.com' })
      .subscribe((c) => (created = c));

    const call = http.expectOne('/api/companies');
    expect(call.request.method).toBe('POST');
    expect(call.request.body).toEqual({ name: 'Acme', websiteUrl: 'https://acme.com' });
    expect(call.request.headers.get('Content-Type')).toBe('application/json');
    call.flush(acme, { status: 201, statusText: 'Created' });
    expect(created).toEqual(acme);
  });

  it('delete calls DELETE on the company url', () => {
    let done = false;
    service.delete('abc').subscribe(() => (done = true));

    const call = http.expectOne('/api/companies/abc');
    expect(call.request.method).toBe('DELETE');
    call.flush('', { status: 204, statusText: 'No Content' });
    expect(done).toBe(true);
  });

  it('fieldErrors returns errors for a 400', () => {
    const error = new HttpErrorResponse({ status: 400, error: { errors: { name: ['Bad'] } } });

    expect(fieldErrors(error)).toEqual({ name: ['Bad'] });
  });

  it('fieldErrors returns null for a 500 or network error', () => {
    expect(fieldErrors(new HttpErrorResponse({ status: 500 }))).toBeNull();
    expect(fieldErrors(new HttpErrorResponse({ status: 0 }))).toBeNull();
    expect(fieldErrors(new HttpErrorResponse({ status: 400, error: 'plain text' }))).toBeNull();
    expect(fieldErrors(new Error('boom'))).toBeNull();
  });
});
