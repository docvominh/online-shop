import { ChangeDetectionStrategy, Component, ViewEncapsulation } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
    selector: 'app-manager-layout',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterLink, RouterLinkActive, RouterOutlet],
    template: `
        <section class="section manager">
            <div class="container is-max-widescreen">
                <div class="tabs is-centered">
                    <ul>
                        <li routerLinkActive="is-active"><a routerLink="/orders">Order</a></li>
                        <li routerLinkActive="is-active"><a routerLink="/revenue">Revenue</a></li>
                        <li routerLinkActive="is-active"><a routerLink="/products">Product</a></li>
                        <li routerLinkActive="is-active"><a routerLink="/tags">Tag</a></li>
                        <li routerLinkActive="is-active"><a routerLink="/inventory">Inventory</a></li>
                        <li routerLinkActive="is-active"><a routerLink="/health">Health</a></li>
                    </ul>
                </div>
                <router-outlet />
            </div>
        </section>
    `,
    // Shared by every manager page, scoped by the .manager class.
    styleUrl: './manager.scss',
    encapsulation: ViewEncapsulation.None,
})
export class ManagerLayoutComponent {}
