import { TableState } from './table-state';

describe('TableState', () => {
    const create = (count: number) => {
        const table = new TableState<{ id: number; name: string }>(row => row.name);
        table.rows.set(Array.from({ length: count }, (_, index) => ({ id: index + 1, name: index % 2 ? 'Busbar' : 'Inverter' })));
        return table;
    };

    it('shows the first page of 25 rows by default', () => {
        const table = create(60);
        expect(table.visible().length).toBe(25);
        expect(table.pageCount()).toBe(3);
    });

    it('moves between pages and stays within range', () => {
        const table = create(60);
        table.goTo(2);
        expect(table.visible().map(row => row.id)).toEqual(Array.from({ length: 10 }, (_, index) => 51 + index));
        table.goTo(9);
        expect(table.page()).toBe(2);
        table.goTo(-1);
        expect(table.page()).toBe(0);
    });

    it('filters case-insensitively and returns to the first page', () => {
        const table = create(60);
        table.goTo(2);
        table.setSearch('  busBAR ');
        expect(table.page()).toBe(0);
        expect(table.filtered().length).toBe(30);
        expect(table.visible().every(row => row.name === 'Busbar')).toBeTrue();
    });

    it('shows every row when the page size is All', () => {
        const table = create(60);
        table.setPageSize(0);
        expect(table.visible().length).toBe(60);
        expect(table.pageCount()).toBe(1);
    });

    it('has one empty page when nothing matches', () => {
        const table = create(5);
        table.setSearch('cable');
        expect(table.visible()).toEqual([]);
        expect(table.pageCount()).toBe(1);
    });
});
