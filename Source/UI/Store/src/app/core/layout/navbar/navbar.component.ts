import { ChangeDetectionStrategy, Component, ElementRef, HostListener, computed, inject, signal } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService, BUSINESS, ButtonLinkDirective } from '@shop/shared';
import { environment } from '../../../../environments/environment';
import { CATEGORIES } from '../../../shared/categories';
import { CartService } from '../../cart.service';

@Component({
    selector: 'app-navbar',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterLink, NgTemplateOutlet, ButtonLinkDirective],
    templateUrl: './navbar.component.html',
    styleUrl: './navbar.component.scss',
})
export class NavbarComponent {
    readonly auth = inject(AuthService);
    private readonly router = inject(Router);
    private readonly elementRef = inject(ElementRef<HTMLElement>);
    readonly categories = CATEGORIES;
    readonly businessName = BUSINESS.name;
    readonly phone = BUSINESS.phone;
    readonly phoneDisplay = BUSINESS.phoneDisplay;
    readonly url = signal(this.router.url);
    readonly productMenuOpen = signal(false);
    readonly userMenuOpen = signal(false);
    // Phones: the search box opens under the header.
    readonly searchOpen = signal(false);
    // Keeps the search text in the box while its results are shown.
    readonly searchText = computed(() => {
        const url = this.router.parseUrl(this.url());
        return this.url().startsWith('/search') ? (url.queryParams['q'] ?? '') : '';
    });
    readonly cartCount = inject(CartService).count;
    readonly isAdmin = computed(() => this.auth.user()?.roles.includes('Admin') ?? false);
    // Admin pages are a separate app (environment.adminUrl).
    readonly adminUrl = environment.adminUrl;
    readonly showManager = computed(() => this.isAdmin() && !!this.adminUrl);
    // Return to the current page after login, except from pages that only make sense once.
    readonly loginReturnUrl = computed(() => (/^\/(login|confirm-email|reset-password)/.test(this.url()) ? '/' : this.url()));
    readonly busy = signal(false);

    constructor() {
        this.router.events
            .pipe(
                filter(event => event instanceof NavigationEnd),
                takeUntilDestroyed(),
            )
            .subscribe(event => {
                this.url.set(event.urlAfterRedirects);
                this.closeMenus();
            });
    }

    @HostListener('document:click', ['$event'])
    onDocumentClick(event: MouseEvent): void {
        if (!this.elementRef.nativeElement.contains(event.target as Node)) this.closeMenus();
    }

    closeMenus(): void {
        this.productMenuOpen.set(false);
        this.userMenuOpen.set(false);
        this.searchOpen.set(false);
    }

    toggleSearch(): void {
        this.searchOpen.update(open => !open);
        // Focus the box once it has rendered, so the keyboard opens straight away.
        if (this.searchOpen()) setTimeout(() => this.elementRef.nativeElement.querySelector('.mobile-search input')?.focus());
    }

    // Header search box: opens the results page; a blank search does nothing.
    search(event: Event, input: HTMLInputElement): void {
        event.preventDefault();
        const q = input.value.trim();
        if (q) void this.router.navigate(['/search'], { queryParams: { q } });
    }

    toggleProductMenu(): void {
        this.productMenuOpen.update(open => !open);
    }

    toggleUserMenu(): void {
        this.userMenuOpen.update(open => !open);
    }

    async logout(): Promise<void> {
        if (this.busy()) return;
        this.busy.set(true);
        try {
            await this.auth.logout();
        } finally {
            this.busy.set(false);
            this.closeMenus();
            await this.router.navigateByUrl('/');
        }
    }
}
