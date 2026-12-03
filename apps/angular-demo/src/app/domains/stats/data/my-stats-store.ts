import { computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { withDevtools, withResource } from '@angular-architects/ngrx-toolkit';
import { signalStore, withComputed, withProps } from '@ngrx/signals';
import { StatsClient } from './stats-client';

/** The signed-in user's statistics (`GET /api/stats/me`), loaded once when the store is created. */
export const MyStatsStore = signalStore(
  withDevtools('my-stats'),
  withProps(() => ({
    _client: inject(StatsClient),
  })),
  withResource((store) => ({
    myStats: rxResource({
      stream: () => store._client.getMine(),
    }),
  })),
  withComputed(({ myStatsValue }) => ({
    days: computed(() => myStatsValue()?.days ?? []),
    total: computed(() => myStatsValue()?.total ?? 0),
    /** The highest daily count, at least 1, so the bars can be scaled to it. */
    maxDayCount: computed(() =>
      Math.max(1, ...(myStatsValue()?.days ?? []).map((day) => day.count))
    ),
  }))
);
