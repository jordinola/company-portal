import { Routes } from '@angular/router';
import { CompaniesPage } from './features/companies/companies-page/companies-page';

export const routes: Routes = [
  { path: '', component: CompaniesPage, title: 'Company Portal' },
  { path: '**', redirectTo: '' },
];
