import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CompanyForm } from './company-form';

describe('CompanyForm', () => {
  let fixture: ComponentFixture<CompanyForm>;
  let element: HTMLElement;
  let http: HttpTestingController;
  let created: number;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(CompanyForm);
    element = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
    created = 0;
    fixture.componentInstance.created.subscribe(() => created++);
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  const input = (id: string) => element.querySelector<HTMLInputElement>(`#${id}`)!;
  const button = () => element.querySelector<HTMLButtonElement>('button[type=submit]')!;
  const text = () => element.textContent ?? '';

  function type(id: string, value: string) {
    input(id).value = value;
    input(id).dispatchEvent(new Event('input'));
    TestBed.tick();
  }

  function submit() {
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    TestBed.tick();
  }

  function fillAndSubmit(name = 'Acme', url = 'https://acme.com') {
    type('company-name', name);
    type('company-website', url);
    submit();
  }

  it('does not send an empty form and shows both required messages', () => {
    submit();

    http.expectNone('/api/companies');
    expect(text()).toContain('Company name is required.');
    expect(text()).toContain('Website URL is required.');
    expect(input('company-name').getAttribute('aria-invalid')).toBe('true');
  });

  it('rejects a name that is too short after trimming', () => {
    fillAndSubmit('  ab  ');

    http.expectNone('/api/companies');
    expect(text()).toContain('Company name must be between 3 and 100 characters.');
  });

  it('rejects a URL without http or https', () => {
    fillAndSubmit('Acme', 'www.acme.com');

    http.expectNone('/api/companies');
    expect(text()).toContain('Enter a full address starting with http:// or https://.');
  });

  it('sends the company, shows success, clears the form and emits created', () => {
    fillAndSubmit('  Acme ', 'HTTPS://acme.com');

    const call = http.expectOne('/api/companies');
    expect(call.request.body).toEqual({ name: 'Acme', websiteUrl: 'HTTPS://acme.com' });
    call.flush({ name: 'Acme' }, { status: 201, statusText: 'Created' });
    TestBed.tick();

    expect(element.querySelector('[role=status]')?.textContent).toContain('"Acme" was added.');
    expect(input('company-name').value).toBe('');
    expect(input('company-website').value).toBe('');
    expect(text()).not.toContain('is required');
    expect(created).toBe(1);
  });

  const unrelated =
    "Company name does not appear to be related to the website domain 'example.com'.";

  function rejectWith(errors: Record<string, string[]>) {
    http.expectOne('/api/companies').flush({ errors }, { status: 400, statusText: 'Bad Request' });
    TestBed.tick();
  }

  it('shows API errors under their fields and keeps the input', () => {
    fillAndSubmit('Acme', 'https://example.com');
    rejectWith({ name: [unrelated] });

    expect(element.querySelector('#company-name-error')?.textContent).toContain(unrelated);
    expect(input('company-name').value).toBe('Acme');
    expect(input('company-website').value).toBe('https://example.com');
    expect(created).toBe(0);
  });

  it("clears a field's API error when it is edited", () => {
    fillAndSubmit('Acme', 'https://example.com');
    rejectWith({ name: [unrelated] });

    type('company-name', 'Example');

    expect(text()).not.toContain(unrelated);
  });

  it('shows other API error keys above the button', () => {
    fillAndSubmit();
    rejectWith({ body: ['The request body must be a valid JSON object.'] });

    expect(element.querySelector('[role=alert]')?.textContent).toContain(
      'The request body must be a valid JSON object.',
    );
  });

  it('shows a general message on a server or network error', () => {
    fillAndSubmit();
    http.expectOne('/api/companies').error(new ProgressEvent('error'));
    TestBed.tick();

    expect(element.querySelector('[role=alert]')?.textContent).toContain(
      'Something went wrong. Please try again.',
    );
    expect(input('company-name').value).toBe('Acme');
    expect(button().disabled).toBe(false);
  });

  it('focuses the first invalid field so its error is read out', () => {
    type('company-name', 'Acme');

    submit();

    expect(document.activeElement).toBe(input('company-website'));
  });

  it('focuses the field the API rejected', () => {
    fillAndSubmit('Acme', 'https://example.com');
    button().focus();

    rejectWith({ name: [unrelated] });

    expect(document.activeElement).toBe(input('company-name'));
    expect(input('company-name').getAttribute('aria-describedby')).toBe('company-name-error');
  });

  it('sends one request when submitted twice', () => {
    fillAndSubmit();
    submit();

    const call = http.expectOne('/api/companies');
    expect(button().disabled).toBe(true);
    call.flush({ name: 'Acme' }, { status: 201, statusText: 'Created' });
  });
});
