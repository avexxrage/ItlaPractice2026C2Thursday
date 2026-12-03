import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

function escape(text: string): string {
  return text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
}

function inline(text: string): string {
  return escape(text)
    .replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>')
    .replace(/(^|[^*])\*(?!\s)(.+?)\*/g, '$1<em>$2</em>');
}

/** Convierte el Markdown simple de los documentos legales a HTML seguro (todo el texto se escapa). */
export function renderMarkdown(source: string): string {
  const lines = source.replace(/<!--[\s\S]*?-->/g, '').split(/\r?\n/);
  const html: string[] = [];
  let paragraph: string[] = [];
  let list: string[] = [];

  const flushParagraph = () => {
    if (paragraph.length) {
      html.push(`<p>${inline(paragraph.join(' '))}</p>`);
      paragraph = [];
    }
  };
  const flushList = () => {
    if (list.length) {
      html.push(`<ul>${list.map((item) => `<li>${inline(item)}</li>`).join('')}</ul>`);
      list = [];
    }
  };

  for (const raw of lines) {
    const line = raw.trim();
    const heading = /^(#{1,4})\s+(.*)$/.exec(line);
    if (!line) {
      flushParagraph();
      flushList();
    } else if (heading) {
      flushParagraph();
      flushList();
      const level = Math.min(heading[1].length + 1, 4);
      html.push(`<h${level}>${inline(heading[2])}</h${level}>`);
    } else if (/^[-*]\s+/.test(line)) {
      flushParagraph();
      list.push(line.replace(/^[-*]\s+/, ''));
    } else {
      flushList();
      paragraph.push(line);
    }
  }

  flushParagraph();
  flushList();
  return html.join('\n');
}

@Component({
  selector: 'app-markdown',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<div class="md" [innerHTML]="html()"></div>`,
  styles: `
    .md { line-height: 1.6; }
    .md ::ng-deep h2 { font-size: 1.3rem; margin: 0 0 8px; }
    .md ::ng-deep h3 { font-size: 1.05rem; margin: 22px 0 8px; }
    .md ::ng-deep h4 { font-size: 1rem; margin: 16px 0 6px; }
    .md ::ng-deep p { margin: 0 0 10px; color: var(--text-2); }
    .md ::ng-deep ul { margin: 0 0 10px; padding-left: 20px; color: var(--text-2); }
    .md ::ng-deep li { margin-bottom: 4px; }
    .md ::ng-deep strong { color: var(--text); }
  `,
})
export class Markdown {
  readonly source = input('');
  protected readonly html = computed(() => renderMarkdown(this.source()));
}
