import { ComponentFixture, TestBed } from '@angular/core/testing';
import { page } from 'vitest/browser';
import { NoticeComponent } from './notice.component';

describe('NoticeComponent', () => {
  let fixture: ComponentFixture<NoticeComponent>;

  async function show(text: string | null): Promise<void> {
    fixture.componentRef.setInput('text', text);
    await fixture.whenStable();
    await Promise.all(document.getAnimations().map((animation: Animation) => animation.finished));
  }

  /** What a person sees at the place of the message. */
  function seen(): Element | null {
    const host: HTMLElement = fixture.nativeElement as HTMLElement;
    const box: DOMRect = host.getBoundingClientRect();
    // What lets every touch through would not be found here.
    host.style.pointerEvents = 'auto';

    return document.elementFromPoint(box.left + box.width / 2, box.top + box.height / 2);
  }

  beforeEach(() => {
    fixture = TestBed.createComponent(NoticeComponent);
  });

  it('should lie above a page that was opened before the message came', async () => {
    await show(null);
    const open: HTMLElement = document.createElement('section');
    Object.assign(open, { className: 'page', popover: 'auto' });
    document.body.append(open);
    onTestFinished(() => {
      open.remove();
    });
    open.showPopover();

    await show('Keine Verbindung zum Server.');

    await expect.element(page.getByText('Keine Verbindung zum Server.')).toBeVisible();
    expect(seen()).toBe(fixture.nativeElement);
    expect(open.matches(':popover-open')).toBe(true);
  });

  it('should be out of sight without a message, and leave every touch to what lies below', async () => {
    await show('Link kopiert');
    const whileThere: string = getComputedStyle(fixture.nativeElement as Element).pointerEvents;

    await show(null);

    expect(whileThere).toBe('none');
    expect(getComputedStyle(fixture.nativeElement as Element).opacity).toBe('0');
  });
});
