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
import { UserStats } from '../data';
import { AdminStatsPage } from './admin-stats-page';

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

describe('AdminStatsPage', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([
          { path: ROUTE_PATHS.adminStats, component: AdminStatsPage },
        ]),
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

  async function open(respond: (req: TestRequest) => void): Promise<void> {
    await harness.navigateByUrl(ROUTE_URLS.adminStats, AdminStatsPage);
    respond(http.expectOne('/api/stats/users'));
    await harness.fixture.whenStable();
    harness.detectChanges();
  }

  function rows(): string[][] {
    return Array.from(element().querySelectorAll('tbody tr')).map((row) =>
      Array.from(row.querySelectorAll('td')).map(
        (cell) => cell.textContent?.trim() ?? ''
      )
    );
  }

  it('lists the users in the order of the service, with the total', async () => {
    await open((req) => req.flush({ items: [alice, bob] }));

    expect(rows().map(([who, count]) => [who, count])).toEqual([
      ['auth0|alice', '3'],
      ['auth0|bob', '1'],
    ]);
    expect(element().textContent).toContain('Spolu dokončených: 4');
  });

  it('shows an empty state', async () => {
    await open((req) => req.flush({ items: [] }));

    expect(rows()).toEqual([['Zatiaľ nikto nič nedokončil.']]);
    expect(element().textContent).not.toContain('Spolu');
  });

  it('shows an error when the list cannot be loaded', async () => {
    await open((req) =>
      req.flush(null, { status: 403, statusText: 'Forbidden' })
    );

    expect(element().querySelector('[role=alert]')?.textContent?.trim()).toBe(
      'Nepodarilo sa načítať štatistiky.'
    );
    expect(element().querySelector('table')).toBeNull();
  });
});
