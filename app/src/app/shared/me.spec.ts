import { TestBed } from '@angular/core/testing';
import { Me } from './me';

describe('Me', () => {
  afterEach(() => {
    localStorage.clear();
  });

  it('should find what a published version has left in this browser', () => {
    // As the second published version wrote it. Phones bring it along after an update, so it stays as it is.
    localStorage.setItem('sidibarrani.name', '"Anna"');
    localStorage.setItem('sidibarrani.alone', '"K7WMQ3"');
    localStorage.setItem('sidibarrani.rules', '{"preset":"Published","rules":null}');
    localStorage.setItem('sidibarrani.levels', '["Strong","Beginner","Good","Strong"]');
    localStorage.setItem('sidibarrani.pace', '{"speed":"Fast","clearByHand":false}');

    const me: Me = TestBed.inject(Me);

    expect(me.name()).toBe('Anna');
    expect(me.alone()).toBe('K7WMQ3');
    expect(me.rules()).toEqual({ preset: 'Published', rules: null });
    expect(me.levels()).toEqual(['Strong', 'Beginner', 'Good', 'Strong']);
    expect(me.pace()).toEqual({ speed: 'Fast', clearByHand: false });
  });
});
