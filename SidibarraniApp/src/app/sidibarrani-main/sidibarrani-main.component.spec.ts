import { ComponentFixture, TestBed } from '@angular/core/testing';

import { SidibarraniMainComponent } from './sidibarrani-main.component';

describe('SidibarraniMainComponent', () => {
  let component: SidibarraniMainComponent;
  let fixture: ComponentFixture<SidibarraniMainComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [ SidibarraniMainComponent ]
    })
    .compileComponents();

    fixture = TestBed.createComponent(SidibarraniMainComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
