import { Component, viewChild } from '@angular/core';
import { CompanyForm } from '../company-form/company-form';
import { CompanyList } from '../company-list/company-list';

@Component({
  selector: 'app-companies-page',
  imports: [CompanyForm, CompanyList],
  templateUrl: './companies-page.html',
  styleUrl: './companies-page.css',
})
export class CompaniesPage {
  protected readonly list = viewChild.required(CompanyList);
}
