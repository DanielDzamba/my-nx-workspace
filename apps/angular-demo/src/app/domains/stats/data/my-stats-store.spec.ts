import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { STATS_API_BASE_URL } from '../../shared/util';
import { MyStatsStore } from './my-stats-store';
import { MyStats } from './stats';

const MY_STATS = 'https://stats.test/api/stats/me';

const stats: MyStats = {
  days: [
    { date: '2026-12-01', count: 0 },
    { date: '2026-12-02', count: 4 },
    { date: '2026-12-03', count: 1 },
  ],
  total: 12,
  streak: 2,
};

describe('MyStatsStore', () => {
  let http: HttpTestingController;
  let store: InstanceType<typeof MyStatsStore>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        MyStatsStore,
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: STATS_API_BASE_URL, useValue: 'https://stats.test' },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    store = TestBed.inject(MyStatsStore);
    TestBed.tick();
  });

  afterEach(() => http.verify());

  async function settle() {
    await TestBed.inject(ApplicationRef).whenStable();
  }

  it('loads the stats from stats-service', async () => {
    http.expectOne(MY_STATS).flush(stats);
    await settle();

    expect(store.myStatsValue()).toEqual(stats);
    expect(store.days()).toEqual(stats.days);
    expect(store.total()).toBe(12);
    expect(store.maxDayCount()).toBe(4);
  });

  it('scales to at least 1 when every day is 0', async () => {
    http.expectOne(MY_STATS).flush({
      ...stats,
      days: [{ date: '2026-12-03', count: 0 }],
    });
    await settle();

    expect(store.maxDayCount()).toBe(1);
  });

  it('has no days before the stats arrive', () => {
    expect(store.days()).toEqual([]);
    expect(store.maxDayCount()).toBe(1);
    http.expectOne(MY_STATS);
  });
});
