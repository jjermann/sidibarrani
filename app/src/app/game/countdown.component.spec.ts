import { ComponentFixture, TestBed } from '@angular/core/testing';
import { CountdownComponent } from './countdown.component';

describe('CountdownComponent', () => {
  let fixture: ComponentFixture<CountdownComponent>;

  function show(milliseconds: number): void {
    fixture.componentRef.setInput('milliseconds', milliseconds);
    TestBed.tick();
  }

  function pass(milliseconds: number): void {
    vi.advanceTimersByTime(milliseconds);
    TestBed.tick();
  }

  function text(): string {
    return (fixture.nativeElement as HTMLElement).textContent.trim();
  }

  function line(): HTMLElement {
    return (fixture.nativeElement as HTMLElement).querySelector('.line__left')!;
  }

  beforeEach(() => {
    vi.useFakeTimers();
    fixture = TestBed.createComponent(CountdownComponent);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('should count down to zero and stay there', () => {
    show(3000);
    const seconds: string[] = [text()];

    for (let second: number = 0; second < 4; second++) {
      pass(1000);
      seconds.push(text());
    }

    expect(seconds).toEqual(['3', '2', '1', '0', '0']);
  });

  it('should go on from what the server says when a view comes in between', () => {
    show(10_000);
    pass(4000);

    show(6000);
    pass(1000);

    expect(text()).toBe('5');
    expect(line().style.width).toBe('50%');
  });
});
