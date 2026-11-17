import { TestBed } from '@angular/core/testing';
import { DevAuth } from './dev-auth';

describe('DevAuth', () => {
  let service: DevAuth;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(DevAuth);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
