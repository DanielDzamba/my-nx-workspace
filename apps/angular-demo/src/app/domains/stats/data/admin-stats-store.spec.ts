import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { STATS_API_BASE_URL } from '../../shared/util';
import { AdminStatsStore } from './admin-stats-store';
import { UserStats } from './stats';

const USER_STATS = 'https://stats.test/api/stats/users';

const alice: UserStats = {
  userId: 'auth0|alice',
  completedCount: 3,
  lastCompletedAt: '2026-12-03T12:00:00Z',
};

const bob: UserStats = {
  userId: 'auth0|bob',
  completedCount: 1,
  lastCompletedAt: '2026-12-01T12:00:00Z',
};

describe('AdminStatsStore', () => {
  let http: HttpTestingController;
  let store: InstanceType<typeof AdminStatsStore>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        AdminStatsStore,
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: STATS_API_BASE_URL, useValue: 'https://stats.test' },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    store = TestBed.inject(AdminStatsStore);
    TestBed.tick();
  });

  afterEach(() => http.verify());

  async function settle() {
    await TestBed.inject(ApplicationRef).whenStable();
  }

  it('loads every user and sums their completed todos', async () => {
    http.expectOne(USER_STATS).flush({ items: [alice, bob] });
    await settle();

    expect(store.users()).toEqual([alice, bob]);
    expect(store.totalCompleted()).toBe(4);
  });

  it('is empty before the list arrives', () => {
    expect(store.users()).toEqual([]);
    expect(store.totalCompleted()).toBe(0);
    http.expectOne(USER_STATS);
  });
});
