import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ROUTE_URLS } from '../../shared/util';
import { AdminStatsStore } from '../data';

/**
 * Completed todos of every user, for admins, from stats-service. The route is guarded by
 * `roleGuard(ROLES.admin)`; the service answers 403 to everyone else anyway.
 */
@Component({
  selector: 'app-admin-stats-page',
  imports: [DatePipe, RouterLink],
  providers: [AdminStatsStore],
  templateUrl: './admin-stats-page.html',
  styleUrl: './admin-stats-page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminStatsPage {
  protected readonly store = inject(AdminStatsStore);
  protected readonly urls = ROUTE_URLS;
}
