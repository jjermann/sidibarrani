import { TestBed } from '@angular/core/testing';
import { Me } from '../shared/me';
import { takeOverFromFirstVersion } from './first-version';

describe('takeOverFromFirstVersion', () => {
  afterEach(() => {
    localStorage.clear();
  });

  it('should lead back to the table that the first version has left', () => {
    localStorage.setItem('sidibarrani.table', '"K7WMQ3"');
    localStorage.setItem('sidibarrani.name', '"Anna"');

    takeOverFromFirstVersion();

    expect(TestBed.inject(Me).alone()).toBe('K7WMQ3');
    expect(TestBed.inject(Me).name()).toBe('Anna');
  });

  it('should do so only once, or a table that was left long ago would come back with every start', () => {
    localStorage.setItem('sidibarrani.table', '"K7WMQ3"');
    takeOverFromFirstVersion();
    localStorage.setItem('sidibarrani.alone', '""');

    takeOverFromFirstVersion();

    expect(TestBed.inject(Me).alone()).toBe('');
  });
});
