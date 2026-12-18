import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ButtonLinkDirective } from './button-link.directive';

@Component({
    standalone: true,
    imports: [ButtonLinkDirective],
    template: `<a appButtonLink (click)="clicks = clicks + 1">Sign out</a>`,
})
class HostComponent {
    clicks = 0;
}

describe('ButtonLinkDirective', () => {
    function render() {
        const fixture = TestBed.createComponent(HostComponent);
        fixture.detectChanges();
        const link = (fixture.nativeElement as HTMLElement).querySelector('a')!;
        return { host: fixture.componentInstance, link };
    }
    const keydown = (key: string) => new KeyboardEvent('keydown', { key, cancelable: true });

    it('makes the link a focusable button', () => {
        // Arrange
        const { link } = render();

        // Act
        link.focus();

        // Assert
        expect(link.getAttribute('role')).toBe('button');
        expect(link.tabIndex).toBe(0);
        expect(document.activeElement).toBe(link);
    });

    for (const key of ['Enter', ' ']) {
        it(`runs the click action on ${key === ' ' ? 'Space' : key} and stops the default action`, () => {
            // Arrange
            const { host, link } = render();
            const event = keydown(key);

            // Act
            link.dispatchEvent(event);

            // Assert
            expect(host.clicks).toBe(1);
            expect(event.defaultPrevented).toBeTrue();
        });
    }

    it('ignores other keys', () => {
        // Arrange
        const { host, link } = render();
        const event = keydown('a');

        // Act
        link.dispatchEvent(event);

        // Assert
        expect(host.clicks).toBe(0);
        expect(event.defaultPrevented).toBeFalse();
    });
});
