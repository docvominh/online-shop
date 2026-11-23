import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { CountryOption } from './address.models';

@Injectable({ providedIn: 'root' })
export class CountryService {
    private readonly http = inject(HttpClient);

    countries(): Promise<CountryOption[]> {
        return firstValueFrom(this.http.get<CountryOption[]>('/api/countries'));
    }
}
