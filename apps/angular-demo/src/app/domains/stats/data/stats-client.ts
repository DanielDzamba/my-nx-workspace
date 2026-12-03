import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { STATS_API_BASE_URL } from '../../shared/util';
import { getMyStats, listUserStats } from './api/functions';
import { MyStats, UserStats } from './stats';

/**
 * API of stats-service (.NET) for the stores, through the functions generated from its contract.
 */
@Injectable({ providedIn: 'root' })
export class StatsClient {
  private readonly http = inject(HttpClient);
  private readonly rootUrl = inject(STATS_API_BASE_URL);

  /** The signed-in user's last 7 days, total and streak. */
  getMine(): Observable<MyStats> {
    return getMyStats(this.http, this.rootUrl).pipe(map((r) => r.body));
  }

  /** Every user with a completed todo, the most completed first. Needs the ADMIN role (403). */
  listUsers(): Observable<UserStats[]> {
    return listUserStats(this.http, this.rootUrl).pipe(
      map((r) => r.body.items)
    );
  }
}
