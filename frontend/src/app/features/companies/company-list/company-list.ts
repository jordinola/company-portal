import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  effect,
  inject,
  linkedSignal,
  signal,
} from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, debounceTime, filter, finalize, map } from 'rxjs';
import {
  CompanyListQuery,
  CompanyListResponse,
  CompanyResponse,
  CompanyService,
  CompanySortField,
  PAGE_SIZE,
  SortDirection,
} from '../company.service';

const SEARCH_DELAY_MS = 300;

interface Column {
  field: CompanySortField;
  label: string;
}

@Component({
  selector: 'app-company-list',
  imports: [DatePipe],
  templateUrl: './company-list.html',
  styleUrl: './company-list.css',
})
export class CompanyList {
  private readonly companies = inject(CompanyService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);
  private readonly typed = new Subject<string>();

  protected readonly columns: Column[] = [
    { field: 'name', label: 'Name' },
    { field: 'domain', label: 'Website' },
    { field: 'createdAt', label: 'Added' },
  ];

  protected readonly search = signal('');
  private readonly sortBy = signal<CompanySortField | null>(null);
  private readonly sortDirection = signal<SortDirection>('asc');
  protected readonly page = signal(1);

  private readonly query = computed<CompanyListQuery>(() => ({
    search: this.search(),
    sortBy: this.sortBy(),
    sortDirection: this.sortDirection(),
    page: this.page(),
  }));

  // Bumping this refetches, even while another request is pending (reload() would be ignored then).
  private readonly version = signal(0);

  // A new query cancels the request still in flight, so old results can't overwrite new ones.
  protected readonly result = rxResource({
    params: () => ({ query: this.query(), version: this.version() }),
    stream: ({ params }) => this.companies.list(params.query),
  });

  // Keeps the last results on screen while the next ones load, so the table and the
  // focused button don't disappear. value() throws while the resource is in its error state.
  protected readonly data = linkedSignal<
    CompanyListResponse | undefined,
    CompanyListResponse | undefined
  >({
    source: () => (this.result.hasValue() ? this.result.value() : undefined),
    computation: (loaded, previous) => loaded ?? previous?.value,
  });

  protected readonly pageCount = computed(() =>
    Math.ceil((this.data()?.totalCount ?? 0) / PAGE_SIZE),
  );

  protected readonly confirmingId = signal<string | null>(null);
  protected readonly deletingId = signal<string | null>(null);
  protected readonly deleteError = signal('');

  constructor() {
    // Deleting the last row of the last page leaves it empty, so step back to the new last page.
    effect(() => {
      const list = this.data();
      if (
        !this.result.isLoading() &&
        list &&
        list.items.length === 0 &&
        list.totalCount > 0 &&
        this.page() > 1
      ) {
        this.page.set(this.pageCount());
      }
    });

    this.typed
      .pipe(
        debounceTime(SEARCH_DELAY_MS),
        map((term) => term.trim()),
        filter((term) => term !== this.search()),
        takeUntilDestroyed(),
      )
      .subscribe((term) => {
        this.search.set(term);
        // Search results come back by relevance until a column is chosen.
        this.sortBy.set(null);
        this.page.set(1);
      });
  }

  /** Shows the first page with fresh data, keeping the current search and sort. */
  reload(): void {
    this.page.set(1);
    this.refetch();
  }

  protected askToDelete(company: CompanyResponse): void {
    this.deleteError.set('');
    this.confirmingId.set(company.id);
    this.focus('[data-confirm]');
  }

  protected cancelDelete(company: CompanyResponse): void {
    this.confirmingId.set(null);
    this.focus(`[data-delete="${company.id}"]`);
  }

  protected delete(company: CompanyResponse): void {
    this.deletingId.set(company.id);
    this.companies
      .delete(company.id)
      .pipe(finalize(() => this.deletingId.set(null)))
      .subscribe({
        next: () => this.afterDelete(),
        error: (error: unknown) => {
          // Already deleted by someone else: the outcome the user wanted.
          if (error instanceof HttpErrorResponse && error.status === 404) {
            this.afterDelete();
            return;
          }

          this.cancelDelete(company);
          this.deleteError.set(`Could not delete "${company.name}". Please try again.`);
        },
      });
  }

  private afterDelete(): void {
    this.confirmingId.set(null);
    this.refetch();
    // The row is going away, so put focus somewhere that stays.
    this.focus('h2');
  }

  private refetch(): void {
    this.version.update((version) => version + 1);
  }

  // The buttons are swapped in and out of the page, which would otherwise drop keyboard focus.
  private focus(selector: string): void {
    afterNextRender(() => this.host.nativeElement.querySelector<HTMLElement>(selector)?.focus(), {
      injector: this.injector,
    });
  }

  protected onSearch(event: Event): void {
    this.typed.next((event.target as HTMLInputElement).value);
  }

  protected sort(field: CompanySortField): void {
    const reverse = this.directionOf(field) === 'asc' ? 'desc' : 'asc';
    this.sortDirection.set(this.directionOf(field) ? reverse : 'asc');
    this.sortBy.set(field);
    this.page.set(1);
  }

  protected ariaSort(field: CompanySortField): 'ascending' | 'descending' | null {
    const direction = this.directionOf(field);
    if (!direction) {
      return null;
    }

    return direction === 'asc' ? 'ascending' : 'descending';
  }

  // The direction a column is sorted in, or null if the list isn't sorted by it.
  private directionOf(field: CompanySortField): SortDirection | null {
    if (this.sortBy()) {
      return this.sortBy() === field ? this.sortDirection() : null;
    }

    // With no column chosen the API returns newest first, unless it is ranking a search.
    return field === 'createdAt' && !this.search() ? 'desc' : null;
  }
}
