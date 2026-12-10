import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  TestRequest,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CompanyResponse } from '../company.service';
import { CompanyList } from './company-list';

function company(name: string): CompanyResponse {
  const domain = `${name.toLowerCase()}.com`;
  return {
    id: name.toLowerCase(),
    name,
    websiteUrl: `https://www.${domain}`,
    domain,
    createdAt: '2026-12-10T12:00:00Z',
  };
}

describe('CompanyList', () => {
  let fixture: ComponentFixture<CompanyList>;
  let element: HTMLElement;
  let http: HttpTestingController;

  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(CompanyList);
    element = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
    TestBed.tick();
  });

  afterEach(() => {
    http.verify({ ignoreCancelled: true });
    vi.useRealTimers();
  });

  const text = () => element.textContent?.replace(/\s+/g, ' ') ?? '';
  const rows = () =>
    [...element.querySelectorAll('tbody tr th')].map((cell) => cell.textContent?.trim());
  const button = (label: string) =>
    [...element.querySelectorAll('button')].find(
      (b) => (b.getAttribute('aria-label') ?? b.textContent?.trim()) === label,
    )!;
  const header = (label: string) =>
    [...element.querySelectorAll('thead th')].find((th) => th.textContent?.includes(label))!;

  async function settle(ms = 0) {
    await vi.advanceTimersByTimeAsync(ms);
    TestBed.tick();
  }

  const nextList = (): TestRequest =>
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/companies');

  async function respond(names: string[], totalCount = names.length) {
    const call = nextList();
    call.flush({ items: names.map(company), totalCount, page: 1, pageSize: 10 });
    await settle();
    return call.request.params;
  }

  async function click(label: string) {
    button(label).click();
    await settle();
  }

  async function search(term: string, wait = 300) {
    const input = element.querySelector<HTMLInputElement>('#company-search')!;
    input.value = term;
    input.dispatchEvent(new Event('input'));
    await settle(wait);
  }

  it('shows loading, then the companies with domain links', async () => {
    expect(text()).toContain('Loading');

    await respond(['Acme', 'Globex']);

    expect(rows()).toEqual(['Acme', 'Globex']);
    expect(text()).toContain('Companies (2)');
    const link = element.querySelector('tbody a')!;
    expect(link.textContent?.trim()).toBe('acme.com');
    expect(link.getAttribute('href')).toBe('https://www.acme.com');
    expect(link.getAttribute('target')).toBe('_blank');
    expect(link.getAttribute('rel')).toBe('noopener noreferrer');
  });

  it('shows "No companies yet." when there are none', async () => {
    await respond([]);

    expect(text()).toContain('No companies yet.');
  });

  it('shows the no-match message for a search', async () => {
    await respond(['Acme']);
    await search('zzz');
    await respond([]);

    expect(text()).toContain('No companies match "zzz".');
  });

  it('shows an error with Retry, which refetches', async () => {
    nextList().flush('', { status: 500, statusText: 'Server Error' });
    await settle();
    expect(element.querySelector('[role=alert]')?.textContent).toContain(
      'Could not load companies.',
    );

    await click('Retry');
    await respond(['Acme']);

    expect(rows()).toEqual(['Acme']);
  });

  it('searches 300ms after typing stops', async () => {
    await respond(['Acme']);

    await search('acme', 299);
    http.expectNone((r) => r.url === '/api/companies');
    await settle(1);

    expect((await respond(['Acme'])).get('search')).toBe('acme');
  });

  it('cancels an older search when a newer one starts', async () => {
    await respond(['Acme']);
    await search('ac');
    const older = nextList();

    await search('acme');

    expect(older.cancelled).toBe(true);
    await respond(['Acme']);
    expect(rows()).toEqual(['Acme']);
  });

  it('sorts by a column and reverses on second click', async () => {
    await respond(['Acme']);
    expect(header('Added').getAttribute('aria-sort')).toBe('descending');

    await click('Name');
    let params = await respond(['Acme']);
    expect([params.get('sortBy'), params.get('sortDirection')]).toEqual(['name', 'asc']);
    expect(header('Name').getAttribute('aria-sort')).toBe('ascending');
    expect(header('Added').getAttribute('aria-sort')).toBeNull();

    await click('Name');
    params = await respond(['Acme']);
    expect(params.get('sortDirection')).toBe('desc');
    expect(header('Name').getAttribute('aria-sort')).toBe('descending');
  });

  it('reverses the default newest-first order when Added is clicked', async () => {
    await respond(['Acme']);

    await click('Added');

    const params = await respond(['Acme']);
    expect([params.get('sortBy'), params.get('sortDirection')]).toEqual(['createdAt', 'asc']);
  });

  it('a new search clears the sort and returns to page 1', async () => {
    await respond(['Acme'], 23);
    await click('Name');
    await respond(['Acme'], 23);
    await click('Next ›');
    await respond(['Globex'], 23);

    await search('acme');

    const params = await respond(['Acme']);
    expect(params.get('page')).toBe('1');
    expect(params.has('sortBy')).toBe(false);
  });

  it('pages forward and back', async () => {
    await respond(['Acme'], 23);
    expect(text()).toContain('Page 1 of 3');
    expect(button('‹ Previous').disabled).toBe(true);

    await click('Next ›');
    expect((await respond(['Globex'], 23)).get('page')).toBe('2');
    expect(text()).toContain('Page 2 of 3');

    await click('‹ Previous');
    expect((await respond(['Acme'], 23)).get('page')).toBe('1');
  });

  it('hides pagination when there is one page', async () => {
    await respond(['Acme']);

    expect(element.querySelector('nav')).toBeNull();
  });

  it('reload goes to page 1 keeping search and sort', async () => {
    await respond(['Acme'], 23);
    await search('acme');
    await respond(['Acme'], 23);
    await click('Name');
    await respond(['Acme'], 23);
    await click('Next ›');
    await respond(['Acme'], 23);

    fixture.componentInstance.reload();
    await settle();

    const params = await respond(['Acme'], 23);
    expect([params.get('page'), params.get('search'), params.get('sortBy')]).toEqual([
      '1',
      'acme',
      'name',
    ]);
  });

  it('reload refetches when already on page 1', async () => {
    await respond(['Acme']);

    fixture.componentInstance.reload();
    await settle();

    await respond(['Acme', 'Globex']);
    expect(rows()).toEqual(['Acme', 'Globex']);
  });

  it('keeps the rows and focus while the next page loads', async () => {
    await respond(['Acme'], 23);
    const next = button('Next ›');
    next.focus();

    await click('Next ›');

    expect(rows()).toEqual(['Acme']);
    expect(text()).toContain('Companies (23)');
    expect(document.activeElement).toBe(next);
    expect(element.querySelector('[aria-busy=true]')).not.toBeNull();
    await respond(['Globex'], 23);
    expect(rows()).toEqual(['Globex']);
    expect(element.querySelector('[aria-busy=true]')).toBeNull();
  });

  it('reloads even while another list request is pending', async () => {
    await respond(['Acme']);
    await click('Name');
    const older = nextList();

    fixture.componentInstance.reload();
    await settle();

    expect(older.cancelled).toBe(true);
    await respond(['Acme', 'Globex']);
    expect(rows()).toEqual(['Acme', 'Globex']);
  });

  describe('delete', () => {
    const deleteCall = () => http.expectOne('/api/companies/acme');
    const noContent = { status: 204, statusText: 'No Content' };

    it('asks for confirmation before deleting', async () => {
      await respond(['Acme']);

      await click('Delete Acme');

      http.expectNone('/api/companies/acme');
      expect(text()).toContain('Delete?');
      expect(button('Yes')).toBeDefined();
      expect(button('Cancel')).toBeDefined();
    });

    it('cancel leaves the company', async () => {
      await respond(['Acme']);
      await click('Delete Acme');

      await click('Cancel');

      expect(text()).not.toContain('Delete?');
      expect(rows()).toEqual(['Acme']);
    });

    it('confirming deletes and reloads the list', async () => {
      await respond(['Acme', 'Globex']);
      await click('Delete Acme');

      await click('Yes');

      expect(button('Yes').disabled).toBe(true);
      const call = deleteCall();
      expect(call.request.method).toBe('DELETE');
      call.flush('', noContent);
      await settle();
      await respond(['Globex']);
      expect(rows()).toEqual(['Globex']);
    });

    it('moves focus to Yes, and back to Delete after Cancel', async () => {
      await respond(['Acme']);

      await click('Delete Acme');
      expect(document.activeElement).toBe(button('Yes'));

      await click('Cancel');
      expect(document.activeElement).toBe(button('Delete Acme'));
    });

    it('moves focus to the list heading after deleting', async () => {
      await respond(['Acme', 'Globex']);
      await click('Delete Acme');
      await click('Yes');

      deleteCall().flush('', noContent);
      await settle();
      await respond(['Globex']);

      expect(document.activeElement).toBe(element.querySelector('h2'));
    });

    it('returns focus to Delete when the delete fails', async () => {
      await respond(['Acme']);
      await click('Delete Acme');
      await click('Yes');

      deleteCall().flush('', { status: 500, statusText: 'Server Error' });
      await settle();

      expect(document.activeElement).toBe(button('Delete Acme'));
    });

    it('moves back a page when the last row on a page is deleted', async () => {
      await respond(['Globex'], 11);
      await click('Next ›');
      await respond(['Acme'], 11);

      await click('Delete Acme');
      await click('Yes');
      deleteCall().flush('', noContent);
      await settle();
      await respond([], 10);

      expect((await respond(['Globex'], 10)).get('page')).toBe('1');
      expect(rows()).toEqual(['Globex']);
    });

    it('just reloads when the company is already gone', async () => {
      await respond(['Acme']);
      await click('Delete Acme');
      await click('Yes');

      deleteCall().flush('', { status: 404, statusText: 'Not Found' });
      await settle();

      await respond([]);
      expect(element.querySelector('[role=alert]')).toBeNull();
      expect(text()).toContain('No companies yet.');
    });

    it('shows an error and keeps the row when delete fails', async () => {
      await respond(['Acme']);
      await click('Delete Acme');
      await click('Yes');

      deleteCall().flush('', { status: 500, statusText: 'Server Error' });
      await settle();

      expect(element.querySelector('[role=alert]')?.textContent).toContain(
        'Could not delete "Acme". Please try again.',
      );
      expect(rows()).toEqual(['Acme']);
      expect(button('Delete Acme').disabled).toBe(false);
    });
  });
});
