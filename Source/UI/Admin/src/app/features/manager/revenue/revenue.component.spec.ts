import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { FIRST_REPORT_YEAR, RevenueComponent } from './revenue.component';

describe('RevenueComponent', () => {
    let http: HttpTestingController;
    const thisYear = new Date().getFullYear();
    const expectYear = (year: number) => http.expectOne(request => request.url === '/api/manager/revenue' && request.params.get('year') === String(year));

    async function render() {
        TestBed.configureTestingModule({ imports: [RevenueComponent], providers: [provideHttpClient(), provideHttpClientTesting()] });
        http = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(RevenueComponent);
        fixture.detectChanges();
        expectYear(thisYear).flush([100, 0, 50, 0, 0, 0, 0, 0, 0, 0, 0, 0]);
        await fixture.whenStable();
        return fixture.componentInstance;
    }
    afterEach(() => http.verify());

    it('offers every year from the first report, newest first', async () => {
        const component = await render();
        expect(component.years[0]).toBe(thisYear);
        expect(component.years.at(-1)).toBe(FIRST_REPORT_YEAR);
    });

    it("loads this year's revenue and its total", async () => {
        const component = await render();
        expect(component.revenue()[0]).toBe(100);
        expect(component.total()).toBe(150);
    });

    it('loads another year when it is selected', async () => {
        const component = await render();

        const loading = component.load(FIRST_REPORT_YEAR);
        expectYear(FIRST_REPORT_YEAR).flush(new Array(12).fill(10));
        await loading;

        expect(component.year()).toBe(FIRST_REPORT_YEAR);
        expect(component.total()).toBe(120);
    });

    it('keeps the selected year when an earlier selection answers last', async () => {
        // Arrange
        const component = await render();
        const first = component.load(FIRST_REPORT_YEAR);
        const second = component.load(thisYear);
        const firstRequest = expectYear(FIRST_REPORT_YEAR);
        const secondRequest = expectYear(thisYear);

        // Act
        secondRequest.flush(new Array(12).fill(1));
        await second;
        firstRequest.flush(new Array(12).fill(10));
        await first;

        // Assert
        expect(component.year()).toBe(thisYear);
        expect(component.total()).toBe(12);
    });

    it('ignores a failure for a year that is no longer selected', async () => {
        // Arrange
        const component = await render();
        const first = component.load(FIRST_REPORT_YEAR);
        const second = component.load(thisYear);
        const firstRequest = expectYear(FIRST_REPORT_YEAR);
        expectYear(thisYear).flush(new Array(12).fill(1));
        await second;

        // Act
        firstRequest.flush(null, { status: 500, statusText: 'Server Error' });
        await first;

        // Assert
        expect(component.error()).toBe('');
        expect(component.total()).toBe(12);
    });

    it('says when the revenue can not be loaded', async () => {
        const component = await render();

        const loading = component.load(thisYear);
        expectYear(thisYear).flush(null, { status: 500, statusText: 'Server Error' });
        await loading;

        expect(component.error()).toBe('Unable to load revenue.');
        expect(component.total()).toBe(0);
    });
});
