import { AfterViewInit, ChangeDetectionStrategy, Component, ElementRef, OnDestroy, computed, inject, signal, viewChild } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { BarController, BarElement, CategoryScale, Chart, LinearScale, Tooltip } from 'chart.js';
import { ManagerService } from '../manager.service';

Chart.register(BarController, BarElement, CategoryScale, LinearScale, Tooltip);

export const FIRST_REPORT_YEAR = 2024;
const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

// Paid orders per month of a year (Melbourne time), as in custom-electrical.
@Component({
    selector: 'app-revenue',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: `
        <div class="level">
            <h1 class="title is-4 level-left mb-0">Revenue</h1>
            <div class="select level-right">
                <select aria-label="Year" (change)="load(+$any($event.target).value)">
                    @for (option of years; track option) {
                        <option [value]="option" [selected]="option === year()">{{ option }}</option>
                    }
                </select>
            </div>
        </div>
        @if (error()) {
            <p class="help is-danger" role="alert">{{ error() }}</p>
        }
        <p class="mb-3">
            Total {{ year() }}: <b>{{ total() | currency: 'AUD' : 'symbol-narrow' }}</b>
        </p>
        <canvas #canvas aria-label="Revenue per month in AUD"></canvas>
    `,
    imports: [CurrencyPipe],
})
export class RevenueComponent implements AfterViewInit, OnDestroy {
    private readonly manager = inject(ManagerService);
    private readonly canvas = viewChild.required<ElementRef<HTMLCanvasElement>>('canvas');
    private chart?: Chart;
    readonly years = Array.from({ length: new Date().getFullYear() - FIRST_REPORT_YEAR + 1 }, (_, index) => FIRST_REPORT_YEAR + index).reverse();
    readonly year = signal(new Date().getFullYear());
    readonly revenue = signal<number[]>([]);
    readonly total = computed(() => this.revenue().reduce((sum, month) => sum + month, 0));
    readonly error = signal('');
    private request = 0;

    ngAfterViewInit(): void {
        this.chart = new Chart(this.canvas().nativeElement, {
            type: 'bar',
            data: { labels: MONTHS, datasets: [{ label: 'AUD', data: [], backgroundColor: '#48c78e' }] },
            options: { scales: { y: { beginAtZero: true, title: { display: true, text: 'AUD' } } } },
        });
        this.load(this.year());
    }

    ngOnDestroy(): void {
        this.chart?.destroy();
    }

    async load(year: number): Promise<void> {
        const request = ++this.request;
        this.year.set(year);
        this.error.set('');
        try {
            const revenue = await this.manager.revenue(year);
            // A slower answer for a year selected before this one.
            if (request !== this.request) return;
            this.revenue.set(revenue);
        } catch {
            if (request !== this.request) return;
            this.revenue.set([]);
            this.error.set('Unable to load revenue.');
        }
        if (this.chart) {
            this.chart.data.datasets[0].data = this.revenue();
            this.chart.update();
        }
    }
}
