import { decodeJwt } from './jwt';

describe('decodeJwt', () => {
    const token = (payload: object) => 'header.' + btoa(JSON.stringify(payload)).replace(/=+$/, '') + '.signature';

    it("reads Identity.Api's short claims", () => {
        expect(decodeJwt(token({ name: 'Shop Admin', email: 'admin@shop.test', roles: 'Admin', exp: 100 }))).toEqual({
            name: 'Shop Admin',
            email: 'admin@shop.test',
            roles: ['Admin'],
            exp: 100,
        });
    });

    it('reads several roles, and none', () => {
        expect(decodeJwt(token({ roles: ['Admin', 'Staff'] }))!.roles).toEqual(['Admin', 'Staff']);
        expect(decodeJwt(token({ name: 'Jo' }))!.roles).toEqual([]);
    });

    it('rejects anything that is not a readable JWT', () => {
        expect(decodeJwt('')).toBeNull();
        expect(decodeJwt('a.b')).toBeNull();
        expect(decodeJwt('a.%%%.c')).toBeNull();
    });
});
