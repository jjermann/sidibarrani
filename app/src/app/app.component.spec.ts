import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { page } from 'vitest/browser';
import { AppComponent } from './app.component';
import { ROUTES } from './app.routes';
import { Notices } from './shared/notices';

describe('AppComponent', () => {
  it('should show a notice wherever one is', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter(ROUTES)] });
    const fixture: ComponentFixture<AppComponent> = TestBed.createComponent(AppComponent);

    TestBed.inject(Notices).show('Dieser Platz ist besetzt.');
    await fixture.whenStable();

    await expect.element(page.getByRole('status')).toMatchTextContent('Dieser Platz ist besetzt.');
  });
});
