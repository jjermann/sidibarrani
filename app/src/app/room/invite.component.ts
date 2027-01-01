import { Component, computed, inject, input, InputSignal, Signal } from '@angular/core';
import { RoomApi } from '../api/room-api';
import { Notices } from '../shared/notices';
import { fill } from '../texts/fill';
import { TEXTS } from '../texts/texts';
import { qrCode } from './qr-code';

/** Addresses that mean "this very device" on every device. */
const ONLY_HERE: string[] = ['localhost', '127.0.0.1', '[::1]'];
/** A reader needs so much white around the code, in fields. */
const EDGE: number = 4;

/**
 * How friends find the table: a picture to photograph, a code to type and the link. Copying and sending are extras, because browsers only
 * allow them on pages with HTTPS.
 */
@Component({
  selector: 'app-invite',
  template: `
    <button type="button" class="open" [class.primary]="isMain()" popovertarget="invite">{{ texts.setup.invite }}</button>
    <div id="invite" class="window" popover>
      <h2 class="box__title">{{ texts.setup.invite }}</h2>
      <p class="soft">{{ texts.setup.inviteHint }}</p>
      @if (dark(); as path) {
        <svg class="picture" role="img" [attr.aria-label]="texts.setup.qrCode" [attr.viewBox]="frame()"><path [attr.d]="path" /></svg>
      }
      <output class="code" [attr.aria-label]="texts.setup.code">{{ code() }}</output>
      <output class="link" [attr.aria-label]="texts.setup.link">{{ link }}</output>
      @if (isOnlyHere) {
        <p>{{ onlyHere }}</p>
      }
      <div class="buttons">
        @if (canCopy) {
          <button type="button" [class.primary]="!canSend" (click)="copy()">{{ texts.setup.copy }}</button>
        }
        @if (canSend) {
          <button type="button" class="primary" (click)="send()">{{ texts.setup.send }}</button>
        }
      </div>
      <div class="option">
        <div>
          <label for="listed">{{ texts.setup.listed }}</label>
          <p id="listed-hint" class="soft">{{ texts.setup.listedHint }}</p>
        </div>
        <input id="listed" type="checkbox" role="switch" aria-describedby="listed-hint" [checked]="isListed()" (change)="toggleListed()" />
      </div>
      <button type="button" popovertarget="invite" popovertargetaction="hide">{{ texts.common.close }}</button>
    </div>
  `,
  styleUrl: './invite.component.scss',
})
export class InviteComponent {
  private readonly api: RoomApi = inject(RoomApi);
  private readonly notices: Notices = inject(Notices);

  /** The code of the table. */
  public readonly code: InputSignal<string> = input.required<string>();
  /** Whether the start page shows it to everybody. */
  public readonly isListed: InputSignal<boolean> = input.required<boolean>();
  /** Whether this is what should happen next. */
  public readonly isMain: InputSignal<boolean> = input<boolean>(false);

  protected readonly texts: typeof TEXTS = TEXTS;
  protected readonly link: string = location.href;
  protected readonly isOnlyHere: boolean = ONLY_HERE.includes(location.hostname);
  protected readonly onlyHere: string = fill(TEXTS.setup.onlyHere, {
    example: location.origin.replace(location.hostname, 'mein-computer.local'),
  });
  protected readonly canCopy: boolean = 'clipboard' in navigator;
  protected readonly canSend: boolean = 'share' in navigator;
  private readonly fields: boolean[][] = qrCode(this.link) ?? [];
  protected readonly frame: Signal<string> = computed(() => {
    const size: number = this.fields.length + 2 * EDGE;

    return `${-EDGE} ${-EDGE} ${size} ${size}`;
  });
  protected readonly dark: Signal<string> = computed(() =>
    this.fields
      .flatMap((row: boolean[], y: number) => row.map((isDark: boolean, x: number) => (isDark ? `M${x} ${y}h1v1h-1z` : '')))
      .join(''),
  );

  protected async copy(): Promise<void> {
    await navigator.clipboard.writeText(this.link);
    this.notices.show(TEXTS.setup.copied);
  }

  // Whoever closes the list of apps has not made a mistake.
  protected async send(): Promise<void> {
    await navigator.share({ title: TEXTS.common.appName, text: TEXTS.setup.shareText, url: this.link }).catch(() => undefined);
  }

  protected async toggleListed(): Promise<void> {
    await this.api.changeListing(this.code(), !this.isListed());
  }
}
