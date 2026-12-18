import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService } from '@shop/shared';

@Component({
    selector: 'app-confirm-email',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterLink],
    templateUrl: './confirm-email.component.html',
})
export class ConfirmEmailComponent implements OnInit {
    private readonly auth = inject(AuthService);
    private readonly query = inject(ActivatedRoute).snapshot.queryParamMap;
    readonly status = signal<'pending' | 'confirmed' | 'failed'>('pending');

    async ngOnInit(): Promise<void> {
        const userId = this.query.get('userId');
        const code = this.query.get('code');
        try {
            if (!userId || !code) throw new Error('Incomplete confirmation link.');
            await this.auth.confirmEmail({ userId, code });
            this.status.set('confirmed');
        } catch {
            this.status.set('failed');
        }
    }
}
