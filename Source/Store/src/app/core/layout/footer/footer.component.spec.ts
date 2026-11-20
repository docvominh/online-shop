import { TestBed } from '@angular/core/testing';
import { FooterComponent } from './footer.component';

describe('FooterComponent', () => {
    function render(): HTMLElement {
        const fixture = TestBed.createComponent(FooterComponent);
        fixture.detectChanges();
        return fixture.nativeElement;
    }

    it('shows the contact and bank details', () => {
        const text = render().textContent!;
        expect(text).toContain('intervale Drive, Avondale Heights, VIC, Australia 3034');
        expect(text).toContain('BSB: 083-004');
        expect(text).toContain('Account no: 879-416-479');
        expect(text).toContain('Account name: QP GLOBAL TRADING PTY LTD');
    });

    it('links the email and phone', () => {
        const element = render();
        expect(element.querySelector('a[href="mailto:dhqbinh@gmail.com"]')).not.toBeNull();
        expect(element.querySelector('a[href="tel:+61481815959"]')?.textContent?.trim()).toBe('+61 481 815 959');
    });

    it('opens Facebook in a new tab without exposing the opener', () => {
        const facebook = render().querySelector<HTMLAnchorElement>('a[title="Facebook"]')!;
        expect(facebook.target).toBe('_blank');
        expect(facebook.rel).toContain('noopener');
    });
});
