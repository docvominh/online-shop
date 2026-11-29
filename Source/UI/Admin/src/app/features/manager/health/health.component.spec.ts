import { ComponentFixture, TestBed, discardPeriodicTasks, fakeAsync, flush, tick } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { HealthReport } from '../manager.models';
import { HEALTH_REFRESH_MS, HEALTH_SERVICES, HealthComponent } from './health.component';

describe('HealthComponent', () => {
    let http: HttpTestingController;
    let fixture: ComponentFixture<HealthComponent>;

    const healthy: HealthReport = {
        status: 'Healthy',
        durationMs: 5,
        checks: [
            { name: 'database', status: 'Healthy', durationMs: 3 },
            { name: 'messaging', status: 'Healthy', durationMs: 0 },
        ],
    };
    const unhealthy: HealthReport = {
        status: 'Unhealthy',
        durationMs: 5,
        checks: [
            { name: 'database', status: 'Unhealthy', durationMs: 3 },
            { name: 'messaging', status: 'Healthy', durationMs: 0 },
        ],
    };

    // Answers each service's request: a report (200, or 503 when Unhealthy) or 'down' for no answer.
    function answer(replies: Partial<Record<string, HealthReport | 'down'>> = {}): void {
        for (const service of HEALTH_SERVICES) {
            const request = http.expectOne(`/api/health/${service.key}`);
            const reply = replies[service.key] ?? healthy;
            if (reply === 'down') request.error(new ProgressEvent('error'), { status: 0 });
            else request.flush(reply, reply.status === 'Unhealthy' ? { status: 503, statusText: 'Service Unavailable' } : {});
        }
    }

    function render(): HealthComponent {
        TestBed.configureTestingModule({ imports: [HealthComponent], providers: [provideHttpClient(), provideHttpClientTesting()] });
        http = TestBed.inject(HttpTestingController);
        fixture = TestBed.createComponent(HealthComponent);
        fixture.detectChanges();
        return fixture.componentInstance;
    }

    const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';

    afterEach(() => {
        fixture.destroy();
        http.verify();
    });

    it("shows every service's status and checks", fakeAsync(() => {
        const component = render();

        answer();
        flush();
        fixture.detectChanges();

        expect(component.services().map(s => s.name)).toEqual(HEALTH_SERVICES.map(s => s.name));
        expect(component.services().every(s => s.report?.status === 'Healthy')).toBeTrue();
        expect(text()).toContain('database');
        expect(component.checkedAt()).not.toBeNull();
        discardPeriodicTasks();
    }));

    it('shows an Unhealthy service from its 503 report, with the failing check', fakeAsync(() => {
        const component = render();

        answer({ order: unhealthy });
        flush();
        fixture.detectChanges();

        const order = component.services().find(s => s.name === 'Order')!;
        expect(order.report?.status).toBe('Unhealthy');
        const database = (fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr')[3].querySelector('span[title="3 ms"]')!;
        expect(database.classList).toContain('is-danger');
        discardPeriodicTasks();
    }));

    it('shows a service that does not answer as unreachable', fakeAsync(() => {
        const component = render();

        answer({ payment: 'down' });
        flush();
        fixture.detectChanges();

        expect(component.services().find(s => s.name === 'Payment')!.report).toBeNull();
        expect(text()).toContain('Unreachable');
        discardPeriodicTasks();
    }));

    it('checks again every 30 seconds and on Refresh', fakeAsync(() => {
        render();
        answer();
        flush();

        tick(HEALTH_REFRESH_MS);
        answer({ product: unhealthy });
        flush();

        (fixture.nativeElement as HTMLElement).querySelector('button')!.click();
        answer();
        flush();
        discardPeriodicTasks();
    }));
});
