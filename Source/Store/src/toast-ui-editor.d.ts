// @toast-ui/editor ships types, but its "exports" map has no "types" entry, so "bundler" resolution cannot find them.
// Declares the part of the API the manager uses.
declare module '@toast-ui/editor' {
    export interface EditorOptions {
        el: HTMLElement;
        previewStyle?: 'tab' | 'vertical';
        initialEditType?: 'markdown' | 'wysiwyg';
        initialValue?: string;
        height?: string;
        autofocus?: boolean;
        events?: { change?: () => void; blur?: () => void };
    }

    export default class Editor {
        constructor(options: EditorOptions);
        getMarkdown(): string;
        setMarkdown(markdown: string, cursorToEnd?: boolean): void;
        destroy(): void;
    }
}
