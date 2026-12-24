import { Routes } from '@angular/router';
import { Menu } from './layouts/menu/menu';

export const routes: Routes = [
  {
    path: '',
    component: Menu,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'inbox' },
      { path: 'inbox', loadComponent: () => import('./inbox/inbox').then((m) => m.Inbox) },
      { path: 'orders', loadComponent: () => import('./orders/orders').then((m) => m.Orders) },
      { path: 'customers', loadComponent: () => import('./customers/customers').then((m) => m.Customers) },
      { path: 'products', loadComponent: () => import('./products/products').then((m) => m.Products) },
      { path: 'services', loadComponent: () => import('./services/services').then((m) => m.Services) },
    ],
  },
  { path: '**', redirectTo: '' },
];
