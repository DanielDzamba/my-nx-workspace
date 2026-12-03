import { computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { withDevtools, withResource } from '@angular-architects/ngrx-toolkit';
import { signalStore, withComputed, withProps } from '@ngrx/signals';
import { StatsClient } from './stats-client';

/** Statistics of all users for admins (`GET /api/stats/users`), loaded once. */
export const AdminStatsStore = signalStore(
  withDevtools('admin-stats'),
  withProps(() => ({
    _client: inject(StatsClient),
  })),
  withResource((store) => ({
    userStats: rxResource({
      stream: () => store._client.listUsers(),
    }),
  })),
  withComputed(({ userStatsValue }) => ({
    users: computed(() => userStatsValue() ?? []),
    totalCompleted: computed(() =>
      (userStatsValue() ?? []).reduce(
        (sum, user) => sum + user.completedCount,
        0
      )
    ),
  }))
);
