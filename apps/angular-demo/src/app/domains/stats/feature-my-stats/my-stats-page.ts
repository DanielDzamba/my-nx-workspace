import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
} from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ROUTE_URLS } from '../../shared/util';
import { MyStatsStore } from '../data';

/**
 * The signed-in user's completed todos from stats-service: the last 7 days as bars, the total
 * and the current streak. Numbers come a moment after a todo is completed (RabbitMQ event).
 */
@Component({
  selector: 'app-my-stats-page',
  imports: [DatePipe, RouterLink],
  providers: [MyStatsStore],
  templateUrl: './my-stats-page.html',
  styleUrl: './my-stats-page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MyStatsPage {
  protected readonly store = inject(MyStatsStore);
  protected readonly urls = ROUTE_URLS;

  protected readonly streakText = computed(() =>
    daysText(this.store.myStatsValue()?.streak ?? 0)
  );

  /** Bar height in percent of the highest day. */
  protected barHeight(count: number): number {
    return (count / this.store.maxDayCount()) * 100;
  }
}

/** Slovak plural: 1 deň, 2–4 dni, 0 / 5+ dní. */
function daysText(count: number): string {
  if (count === 1) return '1 deň';
  if (count >= 2 && count <= 4) return `${count} dni`;
  return `${count} dní`;
}
