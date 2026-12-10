import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CompaniesPage } from './companies-page';

describe('CompaniesPage', () => {
  it('reloads the list after a company is added', async () => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const element: HTMLElement = TestBed.createComponent(CompaniesPage).nativeElement;
    const http = TestBed.inject(HttpTestingController);
    const settle = async () => {
      await vi.advanceTimersByTimeAsync(0);
      TestBed.tick();
    };
    const list = () => http.expectOne((r) => r.method === 'GET' && r.url === '/api/companies');
    const empty = { items: [], totalCount: 0, page: 1, pageSize: 10 };
    TestBed.tick();
    list().flush(empty);
    await settle();

    for (const [id, value] of [
      ['company-name', 'Acme'],
      ['company-website', 'https://acme.com'],
    ]) {
      const input = element.querySelector<HTMLInputElement>(`#${id}`)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    }
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await settle();
    http
      .expectOne((r) => r.method === 'POST')
      .flush({ name: 'Acme' }, { status: 201, statusText: 'Created' });
    await settle();

    list().flush(empty);
    http.verify();
    vi.useRealTimers();
  });
});
