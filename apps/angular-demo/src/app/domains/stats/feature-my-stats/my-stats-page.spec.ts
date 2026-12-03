import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  TestRequest,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ROUTE_PATHS, ROUTE_URLS } from '../../shared/util';
import { MyStats } from '../data';
import { MyStatsPage } from './my-stats-page';

function stats(streak: number): MyStats {
  return {
    days: [
      { date: '2026-11-27', count: 0 },
      { date: '2026-11-28', count: 0 },
      { date: '2026-11-29', count: 0 },
      { date: '2026-11-30', count: 1 },
      { date: '2026-12-01', count: 0 },
      { date: '2026-12-02', count: 4 },
      { date: '2026-12-03', count: 2 },
    ],
    total: 12,
    streak,
  };
}

describe('MyStatsPage', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: ROUTE_PATHS.myStats, component: MyStatsPage }]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create();
  });

  afterEach(() => http.verify());

  function element(): HTMLElement {
    return harness.routeNativeElement as HTMLElement;
  }

  function text(selector: string): string | undefined {
    return element().querySelector(selector)?.textContent?.trim();
  }

  async function open(respond: (req: TestRequest) => void): Promise<void> {
    await harness.navigateByUrl(ROUTE_URLS.myStats, MyStatsPage);
    respond(http.expectOne('/api/stats/me'));
    await harness.fixture.whenStable();
    harness.detectChanges();
  }

  it('shows the total, the streak and a bar per day', async () => {
    await open((req) => req.flush(stats(2)));

    expect(text('[data-testid=total]')).toBe('12');
    expect(text('[data-testid=streak]')).toBe('2 dni');
    const days = Array.from(element().querySelectorAll('.days li'));
    expect(days.map((day) => day.querySelector('.date')?.textContent)).toEqual([
      '27.11.',
      '28.11.',
      '29.11.',
      '30.11.',
      '1.12.',
      '2.12.',
      '3.12.',
    ]);
    // The highest day is the full height, the others relative to it
    const heights = days.map(
      (day) => (day.querySelector('.bar') as HTMLElement).style.height
    );
    expect(heights.slice(-3)).toEqual(['0%', '100%', '50%']);
  });

  it.each([
    [0, '0 dní'],
    [1, '1 deň'],
    [4, '4 dni'],
    [5, '5 dní'],
  ])('writes a streak of %i as "%s"', async (streak, expected) => {
    await open((req) => req.flush(stats(streak)));

    expect(text('[data-testid=streak]')).toBe(expected);
  });

  it('shows an error when the stats cannot be loaded', async () => {
    await open((req) =>
      req.flush(null, { status: 503, statusText: 'Service Unavailable' })
    );

    expect(text('[role=alert]')).toBe('Nepodarilo sa načítať štatistiky.');
    expect(element().querySelector('.days')).toBeNull();
  });
});
