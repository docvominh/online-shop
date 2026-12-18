import { ChangeDetectionStrategy, Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HealthReport } from '../manager.models';
import { ManagerService } from '../manager.service';

// The services behind /api/health/<key> (proxy.conf.mjs).
export const HEALTH_SERVICES = [
    { key: 'identity', name: 'Identity' },
    { key: 'product', name: 'Product' },
    { key: 'inventory', name: 'Inventory' },
    { key: 'order', name: 'Order' },
    { key: 'payment', name: 'Payment' },
];
export const HEALTH_REFRESH_MS = 30_000;

// report is null when the service didn't answer.
export interface ServiceHealth {
    name: string;
    report: HealthReport | null;
}

const TAGS: Record<string, string> = { Healthy: 'is-success', Degraded: 'is-warning', Unhealthy: 'is-danger' };

// Each service's /health/ready: its database, message bus and (Product) Blob storage. Degraded (e.g. the message bus is
// down) keeps serving: the outbox sends the messages later.
@Component({
    selector: 'app-health',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [DatePipe],
    template: `
        <div class="level">
            <h1 class="title is-4 level-left mb-0">Health</h1>
            <div class="level-right">
                @if (checkedAt(); as at) {
                    <span class="has-text-grey mr-3">Checked at {{ at | date: 'mediumTime' }}</span>
                }
                <button type="button" class="button" [class.is-loading]="loading()" (click)="load()">Refresh</button>
            </div>
        </div>
        <table class="table is-fullwidth">
            <thead>
                <tr>
                    <th>Service</th>
                    <th>Status</th>
                    <th>Checks</th>
                </tr>
            </thead>
            <tbody>
                @for (service of services(); track service.name) {
                    <tr>
                        <td class="has-text-weight-bold">{{ service.name }}</td>
                        <td>
                            <span class="tag" [class]="tag(service.report?.status)">{{ service.report?.status ?? 'Unreachable' }}</span>
                        </td>
                        <td>
                            @for (check of service.report?.checks ?? []; track check.name) {
                                <span class="tag mr-2 mb-1" [class]="tag(check.status)" [title]="check.durationMs + ' ms'">{{ check.name }}</span>
                            } @empty {
                                <span class="has-text-grey">No answer</span>
                            }
                        </td>
                    </tr>
                }
            </tbody>
        </table>
        <p class="has-text-grey">Refreshes every 30 seconds. Degraded keeps serving; Unhealthy can't handle requests.</p>
    `,
})
export class HealthComponent implements OnInit, OnDestroy {
    private readonly manager = inject(ManagerService);
    private timer?: ReturnType<typeof setInterval>;
    readonly services = signal<ServiceHealth[]>([]);
    readonly checkedAt = signal<Date | null>(null);
    readonly loading = signal(false);

    ngOnInit(): void {
        this.load();
        this.timer = setInterval(() => this.load(), HEALTH_REFRESH_MS);
    }

    ngOnDestroy(): void {
        clearInterval(this.timer);
    }

    async load(): Promise<void> {
        this.loading.set(true);
        const reports = await Promise.all(HEALTH_SERVICES.map(service => this.manager.health(service.key)));
        this.services.set(HEALTH_SERVICES.map((service, index) => ({ name: service.name, report: reports[index] })));
        this.checkedAt.set(new Date());
        this.loading.set(false);
    }

    // The Bulma colour; no answer is red.
    tag(status: string | undefined): string {
        return TAGS[status ?? ''] ?? 'is-danger';
    }
}
