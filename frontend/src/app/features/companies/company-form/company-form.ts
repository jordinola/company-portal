import {
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  inject,
  output,
  signal,
} from '@angular/core';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { finalize } from 'rxjs';
import { CompanyService, fieldErrors } from '../company.service';

const NAME_MIN = 3;
const NAME_MAX = 100;
const URL_MAX = 2048;

// The API trims the name before measuring it, so the form does too.
function nameLength({ value }: AbstractControl<string>): ValidationErrors | null {
  const length = value.trim().length;
  return length > 0 && (length < NAME_MIN || length > NAME_MAX) ? { length: true } : null;
}

function required({ value }: AbstractControl<string>): ValidationErrors | null {
  return value.trim() ? null : { required: true };
}

@Component({
  selector: 'app-company-form',
  imports: [ReactiveFormsModule],
  templateUrl: './company-form.html',
  styleUrl: './company-form.css',
})
export class CompanyForm {
  private readonly companies = inject(CompanyService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  readonly created = output<void>();

  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [required, nameLength]],
    websiteUrl: [
      '',
      [required, Validators.maxLength(URL_MAX), Validators.pattern(/^\s*https?:\/\/\S+\s*$/i)],
    ],
  });

  protected readonly submitting = signal(false);
  protected readonly successMessage = signal('');
  protected readonly formError = signal('');

  protected submit(): void {
    if (this.submitting()) {
      return;
    }

    this.successMessage.set('');
    this.formError.set('');

    // Drop messages from the last attempt so they don't block this one.
    Object.values(this.form.controls).forEach((control) => control.updateValueAndValidity());

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }

    const { name, websiteUrl } = this.form.getRawValue();
    const request = { name: name.trim(), websiteUrl: websiteUrl.trim() };

    this.submitting.set(true);
    this.companies
      .create(request)
      .pipe(finalize(() => this.submitting.set(false)))
      .subscribe({
        next: () => {
          this.successMessage.set(`"${request.name}" was added.`);
          this.form.reset();
          this.created.emit();
        },
        error: (error: unknown) => this.showError(error),
      });
  }

  protected errorFor(field: 'name' | 'websiteUrl'): string {
    const control = this.form.controls[field];
    if (!control.touched || !control.errors) {
      return '';
    }

    const server: unknown = control.errors['server'];
    if (typeof server === 'string') {
      return server;
    }

    if (field === 'name') {
      return control.errors['required']
        ? 'Company name is required.'
        : `Company name must be between ${NAME_MIN} and ${NAME_MAX} characters.`;
    }

    if (control.errors['required']) {
      return 'Website URL is required.';
    }

    return control.errors['maxlength']
      ? `Website URL must be at most ${URL_MAX} characters.`
      : 'Enter a full address starting with http:// or https://.';
  }

  private showError(error: unknown): void {
    const errors = fieldErrors(error);
    if (!errors) {
      this.formError.set('Something went wrong. Please try again.');
      return;
    }

    const other: string[] = [];
    for (const [key, messages] of Object.entries(errors)) {
      if (key === 'name' || key === 'websiteUrl') {
        const control = this.form.controls[key];
        // Editing the field re-runs its validators, which clears this.
        control.setErrors({ server: messages.join(' ') });
        control.markAsTouched();
      } else {
        other.push(...messages);
      }
    }

    this.formError.set(other.join(' '));
    this.focusFirstInvalid();
  }

  // Moving focus to the field makes screen readers announce the error linked to it.
  private focusFirstInvalid(): void {
    afterNextRender(
      () => this.host.nativeElement.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus(),
      { injector: this.injector },
    );
  }
}
