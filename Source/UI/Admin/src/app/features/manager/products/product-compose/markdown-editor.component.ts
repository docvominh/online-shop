import { AfterViewInit, ChangeDetectionStrategy, Component, ElementRef, OnDestroy, forwardRef, inject, viewChild } from '@angular/core';
import { DOCUMENT } from '@angular/common';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import Editor from '@toast-ui/editor';

const STYLESHEET_ID = 'toastui-editor-css';

// Toast UI markdown editor as a form control; the value is Markdown.
@Component({
    selector: 'app-markdown-editor',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    template: '<div #host></div>',
    providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => MarkdownEditorComponent), multi: true }],
})
export class MarkdownEditorComponent implements ControlValueAccessor, AfterViewInit, OnDestroy {
    private readonly document = inject(DOCUMENT);
    private readonly host = viewChild.required<ElementRef<HTMLElement>>('host');
    private editor?: Editor;
    // Value written before the editor exists.
    private value = '';
    private onChange: (value: string) => void = () => {};
    private onTouched: () => void = () => {};

    ngAfterViewInit(): void {
        this.loadStylesheet();
        this.editor = new Editor({
            el: this.host().nativeElement,
            previewStyle: 'vertical',
            initialEditType: 'markdown',
            initialValue: this.value,
            height: '500px',
            autofocus: false,
            events: {
                change: () => this.onChange(this.editor!.getMarkdown()),
                blur: () => this.onTouched(),
            },
        });
    }

    ngOnDestroy(): void {
        this.editor?.destroy();
    }

    writeValue(value: string | null): void {
        this.value = value ?? '';
        this.editor?.setMarkdown(this.value, false);
    }

    registerOnChange(onChange: (value: string) => void): void {
        this.onChange = onChange;
    }

    registerOnTouched(onTouched: () => void): void {
        this.onTouched = onTouched;
    }

    // angular.json emits the editor CSS without injecting it, so only manager pages download it.
    private loadStylesheet(): void {
        if (this.document.getElementById(STYLESHEET_ID)) return;
        const link = this.document.createElement('link');
        link.id = STYLESHEET_ID;
        link.rel = 'stylesheet';
        link.href = 'toastui-editor.css';
        this.document.head.appendChild(link);
    }
}
