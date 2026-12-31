import { ErrorHandler } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Notices } from './notices';
import { VisibleErrors } from './visible-errors';

describe('VisibleErrors', () => {
  it('should tell the person that something went wrong, and the console what', () => {
    const logged = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    TestBed.configureTestingModule({ providers: [{ provide: ErrorHandler, useClass: VisibleErrors }] });
    const error: Error = new Error('no clipboard');

    TestBed.inject(ErrorHandler).handleError(error);

    expect(TestBed.inject(Notices).current()).toBe('Das hat nicht geklappt.');
    expect(logged).toHaveBeenCalledWith(error);
    logged.mockRestore();
  });
});
