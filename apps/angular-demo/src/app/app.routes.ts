import { Route } from '@angular/router';
import { ROLES, authGuard, roleGuard } from './domains/shared/data';
import { ROUTE_PATHS } from './domains/shared/util';

export const appRoutes: Route[] = [
  {
    path: ROUTE_PATHS.home,
    pathMatch: 'full',
    loadComponent: () =>
      import('./domains/shared/feature-home').then((m) => m.HomePage),
  },
  {
    path: ROUTE_PATHS.todos,
    canActivate: [authGuard],
    loadComponent: () =>
      import('./domains/todos/feature-todo-list').then((m) => m.TodoListPage),
  },
  {
    path: ROUTE_PATHS.todoDetail,
    canActivate: [authGuard],
    loadComponent: () =>
      import('./domains/todos/feature-todo-detail').then(
        (m) => m.TodoDetailPage
      ),
  },
  {
    path: ROUTE_PATHS.adminTodos,
    canActivate: [roleGuard(ROLES.admin)],
    loadComponent: () =>
      import('./domains/todos/feature-admin-todo-list').then(
        (m) => m.AdminTodoListPage
      ),
  },
  {
    path: ROUTE_PATHS.adminUsers,
    canActivate: [roleGuard(ROLES.admin)],
    loadComponent: () =>
      import('./domains/users/feature-admin-user-list').then(
        (m) => m.AdminUserListPage
      ),
  },
  {
    path: ROUTE_PATHS.myStats,
    canActivate: [authGuard],
    loadComponent: () =>
      import('./domains/stats/feature-my-stats').then((m) => m.MyStatsPage),
  },
  {
    path: ROUTE_PATHS.adminStats,
    canActivate: [roleGuard(ROLES.admin)],
    loadComponent: () =>
      import('./domains/stats/feature-admin-stats').then(
        (m) => m.AdminStatsPage
      ),
  },
  {
    path: ROUTE_PATHS.accountBlocked,
    loadComponent: () =>
      import('./domains/shared/feature-account-blocked').then(
        (m) => m.AccountBlockedPage
      ),
  },
  { path: '**', redirectTo: ROUTE_PATHS.home },
];
