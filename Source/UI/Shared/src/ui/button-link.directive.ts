import { Directive, ElementRef, inject } from '@angular/core';

// An <a> without href that runs an action: Bulma styles navbar and table links, not buttons. Makes it reachable by Tab
// and pressable with Enter or Space, as a <button> would be.
@Directive({
    selector: 'a[appButtonLink]',
    standalone: true,
    host: {
        role: 'button',
        tabindex: '0',
        '(keydown.enter)': 'press($event)',
        '(keydown.space)': 'press($event)',
    },
})
export class ButtonLinkDirective {
    private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);

    // Space would otherwise scroll the page.
    press(event: Event): void {
        event.preventDefault();
        this.element.nativeElement.click();
    }
}
