import { ComponentFixture, TestBed } from '@angular/core/testing';

// Component being tested.
import { PatientSearch } from './patient-search';

// Services that the component normally injects.
// We will replace them with test doubles.
import { DevAuth } from '../../services/dev-auth';
import { Patient } from '../../services/patient';

// Defines the structure of patient records returned
// by the mocked patient search service.
import { PatientResponse } from '../../models/patient-response';

// Creates Observables containing controlled test responses.
// of() emits a successful response.
// throwError() emits an error instead.
// Subject allows a test to control when a response arrives.
import { of, throwError, Subject } from 'rxjs';

// Vitest provides functions for creating test doubles.
import { vi } from 'vitest';


describe('PatientSearch', () => {
  let component: PatientSearch;
  let fixture: ComponentFixture<PatientSearch>;

    /**
   * Mock authentication service.
   *
   * vi.fn() creates a function that Vitest can monitor.
   *
   * Rather than requesting a real JWT from ASP.NET Core,
   * this mock returns a synthetic token.
   */
  const mockDevAuth = {
    getDevelopmentToken: vi.fn(() =>
      of({ access_token: 'test-jwt' })
    )
  };


    /**
     * Mock patient service.
     *
     * The function signature matches the real Patient service:
     *
     * searchPatients(lastName: string, accessToken: string)
     *
     * The parameters allow individual tests to inspect
     * the surname and JWT supplied by the component.
     */
    const mockPatientService = {

      searchPatients: vi.fn(
        (_lastName: string, _accessToken: string) =>

          // Return an empty patient collection by default.
          // Individual tests can override this behaviour.
          of([] as PatientResponse[])
      )

    };


  beforeEach(async () => {
    // Reset the recorded calls and configured behaviour
    // of both mock functions before each test.
    //
    // This prevents one test from affecting another.
    mockDevAuth.getDevelopmentToken.mockReset();
    mockPatientService.searchPatients.mockReset();

    // Restore the default authentication response.
    //
    // Each test starts with a successful synthetic JWT.
    mockDevAuth.getDevelopmentToken.mockImplementation(() =>
      of({ access_token: 'test-jwt' })
    );

    // Restore the default patient search response.
    //
    // Each test starts with an empty patient collection.
    // Individual tests can override this response.
    mockPatientService.searchPatients.mockImplementation(() =>
      of([] as PatientResponse[])
    );



    // Configure Angular's testing environment.
    await TestBed.configureTestingModule({

      // Import the standalone PatientSearch component.
      imports: [PatientSearch],

      // Replace the real services with our mock objects.
      //
      // provide:
      // Identifies the service Angular is being asked for.
      //
      // useValue:
      // Supplies our mock object instead of creating
      // an instance of the real service.
      providers: [
        { provide: DevAuth, useValue: mockDevAuth },
        { provide: Patient, useValue: mockPatientService }
      ]

    }).compileComponents();

      fixture = TestBed.createComponent(PatientSearch);
      component = fixture.componentInstance;
      await fixture.whenStable();
    });




    it('should create', () => {
      expect(component).toBeTruthy();
    });

   /**
   * Verify that a successful patient search updates
   * the component with the returned patient records.
   *
   * Both services are mocked, so this test does not
   * contact the real ASP.NET Core API.
   */

   it('should retrieve patients after a successfull search', () => {

      // Arrange: create a synthetic patient response.
      //
      // The object follows our PatientResponse interface.
      const testPatients: PatientResponse[] = [
        {
          nhsNumber: '9999999999',
          firstName: 'Test',
          lastName: 'Williams'
        }
      ];
      // Configure the patient service mock to return
      // our synthetic patient collection.
      mockPatientService.searchPatients.mockReturnValue(
        of(testPatients)
      );

      // Supply the surname that the user would enter.
      component.lastName = 'Williams';

      // Act: execute the component's search method.
      component.searchPatients();

       // Assert: the authentication service was called.
      expect(
        mockDevAuth.getDevelopmentToken
       ).toHaveBeenCalledTimes(1);

       // Assert: the patient service received the
       // correct surname and synthetic JWT.
       expect(mockPatientService.searchPatients).toHaveBeenCalledWith('Williams', 'test-jwt');


       // Assert: the patients Signal contains
       // the returned patient collection.
       expect(component.patients()).toEqual(testPatients);

       // Assert: the component records that a search
       // has completed and results are ready to display.
       expect(component.hasSearched()).toBe(true);

       // Assert: the search completed successfully.
       expect(component.errorMessage()).toBeNull();

       // Assert : the loading state has been cleared.
       expect(component.isLoading()).toBe(false);
    });


    /**
     * Verify that a successful search returning no patients
     * is treated as a completed search, not an error.
     */
    it('should handle an empty patient search result', () => {

      // Arrange: configure the mock patient service
      // to return an empty patient collection.
      mockPatientService.searchPatients.mockReturnValue(
        of([] as PatientResponse[])
      );

      // Enter a surname with no matching patients.
      component.lastName = 'Nonexistent';

      // Act: perform the search.
      component.searchPatients();

      // Assert: the patient service received the
      // correct surname and synthetic JWT.
      expect(
        mockPatientService.searchPatients
      ).toHaveBeenCalledWith('Nonexistent', 'test-jwt');

      // Assert: the patient collection is empty.
      expect(component.patients()).toEqual([]);

      // Assert: the search completed successfully,
      // even though no records were returned.
      expect(component.hasSearched()).toBe(true);

      // Assert: no error occurred.
      expect(component.errorMessage()).toBeNull();

      // Assert: the loading indicator is no longer active.
      expect(component.isLoading()).toBe(false);

      // Refresh the component template after the Signal updates.
      fixture.detectChanges();

      // Retrieve the rendered HTML.
      const compiled = fixture.nativeElement as HTMLElement;

      // Assert: Angular displays the empty-results message.
      expect(compiled.textContent)
        .toContain('No matching patients found.');
    });

    /**
     * Verify that an authentication failure is handled
     * without attempting to search for patients.
    */

    it('should handle an authentication failure', () => {
      // Arrange: configure the authentication mock
      // to return an error instead of a JWT.
      mockDevAuth.getDevelopmentToken.mockReturnValue(
        throwError(() => new Error('Authentication unavailable'))
      );

      // Supply a valid surname.
      component.lastName = 'Williams';

      // Act: attempt to search for patients.
      component.searchPatients();

      // Assert: authentication was attempted once.
      expect(
        mockDevAuth.getDevelopmentToken).toHaveBeenCalledTimes(1);

        // Assert: the patient service was never called because authentication failed.
        expect(mockPatientService.searchPatients).not.toHaveBeenCalled();

        // Assert: the patient service was never called because authentication failed.
        expect(component.errorMessage()).toBe('Unable to authenticate. Please try again.');

        // Assert: no patient results were returned.
        expect(component.patients()).toEqual([]);

        // Assert: the search was not completed successfully.
        expect(component.hasSearched()).toBe(false);

        // Assert: the loading state was cleared.
        expect(component.isLoading()).toBe(false);

        //Refresh the rendered Angular template.
        fixture.detectChanges();

        // Assert: the error is visiable to the user.
        const compiled = fixture.nativeElement as HTMLElement;

        expect(compiled.textContent).toContain('Unable to authenticate. Please try again.');
    });


    /**
     * Verify that a patient-search service failure
     * is handled after authentication succeeds.
     */
    it('should handle a patient search service failure', () => {

      // Arrange: simulate an HTTP 500 error
      // from the patient-search service.
      mockPatientService.searchPatients.mockReturnValue(
        throwError(() => ({ status: 500 }))
      );

      // Supply a valid surname.
      component.lastName = 'Williams';

      // Act: execute the search.
      component.searchPatients();

      // Assert: authentication succeeded.
      expect(
        mockDevAuth.getDevelopmentToken
      ).toHaveBeenCalledTimes(1);

      // Assert: the patient service was called
      // with the correct surname and JWT.
      expect(
        mockPatientService.searchPatients
      ).toHaveBeenCalledWith('Williams', 'test-jwt');

      // Assert: the component displays the
      // general patient-search error message.
      expect(component.errorMessage()).toBe(
        'An error occurred while searching for patients.'
      );

      // Assert: no patient results were stored.
      expect(component.patients()).toEqual([]);

      // Assert: the search did not complete successfully.
      expect(component.hasSearched()).toBe(false);

      // Assert: the loading state was cleared.
      expect(component.isLoading()).toBe(false);

      // Refresh the Angular template.
      fixture.detectChanges();

      // Assert: the error message is visible.
      const compiled = fixture.nativeElement as HTMLElement;

      expect(compiled.textContent).toContain(
        'An error occurred while searching for patients.'
      );
    });




    /**
     * Verify that the component handles HTTP 401
     * when the patient-search API rejects the JWT.
     */
    it('should handle an unauthorized patient search', () => {

      // Arrange: simulate HTTP 401 Unauthorized
      // from the patient-search service.
      mockPatientService.searchPatients.mockReturnValue(
        throwError(() => ({ status: 401 }))
      );

      // Supply a valid surname.
      component.lastName = 'Williams';

      // Act: perform the search.
      component.searchPatients();

      // Assert: authentication was attempted.
      expect(
        mockDevAuth.getDevelopmentToken
      ).toHaveBeenCalledTimes(1);

      // Assert: the patient service received
      // the surname and synthetic JWT.
      expect(
        mockPatientService.searchPatients
      ).toHaveBeenCalledWith('Williams', 'test-jwt');

      // Assert: the specific authentication error
      // is stored in the component.
      expect(component.errorMessage()).toBe(
        'Authentication failed. Unable to search for patients.'
      );

      // Assert: no results were returned.
      expect(component.patients()).toEqual([]);

      // Assert: no successful search was completed.
      expect(component.hasSearched()).toBe(false);

      // Assert: the loading state was cleared.
      expect(component.isLoading()).toBe(false);

      // Refresh the rendered template.
      fixture.detectChanges();

      // Assert: the error is visible to the user.
      const compiled = fixture.nativeElement as HTMLElement;

      expect(compiled.textContent).toContain(
        'Authentication failed. Unable to search for patients.'
      );
    });



    /**
     * Verify that an empty or whitespace-only surname
     * does not trigger authentication or patient searching.
     */
    it('should not search when the surname is blank', () => {

      // Arrange: enter a surname containing only spaces.
      component.lastName = '   ';

      // Act: attempt to perform the search.
      component.searchPatients();

      // Assert: authentication was never requested.
      expect(
        mockDevAuth.getDevelopmentToken
      ).not.toHaveBeenCalled();

      // Assert: the patient-search service was never called.
      expect(
        mockPatientService.searchPatients
      ).not.toHaveBeenCalled();

      // Assert: no search was completed.
      expect(component.hasSearched()).toBe(false);

      // Assert: the patient collection remains empty.
      expect(component.patients()).toEqual([]);

      // Assert: the loading state remains inactive.
      expect(component.isLoading()).toBe(false);
    });



    /**
     * Verify that the loading state remains active
     * while the patient service response is pending,
     * and becomes inactive when the response completes.
     */
    it('should manage loading state during a patient search', () => {

      // Arrange: create a Subject that allows the test
      // to control when the patient service responds.
      const patientResponse = new Subject<PatientResponse[]>();

      // Configure the mock to return our Subject
      // instead of immediately returning patient records.
      mockPatientService.searchPatients.mockReturnValue(
        patientResponse.asObservable()
      );

      // Supply a valid surname.
      component.lastName = 'Williams';

      // Act: start the search.
      component.searchPatients();

      // Assert: the request is still pending.
      expect(component.isLoading()).toBe(true);

      // Assert: no search has completed yet.
      expect(component.hasSearched()).toBe(false);

      // CONTROL PART
      // Simulate the patient service returning a response.
      patientResponse.next([]);

      // Complete the simulated HTTP response.
      patientResponse.complete();

      // Assert: the search has now completed.
      expect(component.hasSearched()).toBe(true);

      // Assert: the loading state has been cleared.
      expect(component.isLoading()).toBe(false);
    });



    /**
     * Verify that switchMap cancels the previous search
     * when the user starts a newer patient search.
     */
    it('should ignore an earlier search after a newer search starts', () => {

      // Arrange: create separate Subjects for the
      // first and second patient-search requests.
      const williamsResponse = new Subject<PatientResponse[]>();
      const smithResponse = new Subject<PatientResponse[]>();

      // Configure the mock to return the appropriate
      // Observable depending on the requested surname.
      // mockImplementation overrides the mockPatientService method with either of the responses below.

      mockPatientService.searchPatients.mockImplementation(
        (surname: string) => {

          if (surname === 'Williams') {
            return williamsResponse.asObservable();
          }

          return smithResponse.asObservable();
        }
      );

      // Act: start the first search.
      component.lastName = 'Williams';
      component.searchPatients();

      // Assert: the first search is pending.
      expect(component.isLoading()).toBe(true);

      // Act: start a second search before the first finishes.
      component.lastName = 'Smith';
      component.searchPatients();

      // Assert: both search requests were initiated.
      expect(
        mockPatientService.searchPatients
      ).toHaveBeenCalledTimes(2);

      // Arrange: create synthetic results for each search.
      const williamsPatients: PatientResponse[] = [
        {
          nhsNumber: '9999999991',
          firstName: 'Test',
          lastName: 'Williams'
        }
      ];

      const smithPatients: PatientResponse[] = [
        {
          nhsNumber: '9999999992',
          firstName: 'Test',
          lastName: 'Smith'
        }
      ];

      // Act: simulate the cancelled Williams request
      // producing a late response.
      williamsResponse.next(williamsPatients);
      williamsResponse.complete();

      // Assert: the earlier response was ignored.
      expect(component.patients()).toEqual([]);
      expect(component.hasSearched()).toBe(false);

      // Assert: the newer Smith search is still pending.
      expect(component.isLoading()).toBe(true);

      // Act: deliver the Smith response.
      smithResponse.next(smithPatients);
      smithResponse.complete();

      // Assert: only the latest results were stored.
      expect(component.patients()).toEqual(smithPatients);

      // Assert: the search completed successfully.
      expect(component.hasSearched()).toBe(true);

      // Assert: loading has finished.
      expect(component.isLoading()).toBe(false);
    });



    /**
     * Verify that the component can recover from a failed
     * patient search when the user performs another search.
     */
    it('should recover after a patient search failure', () => {

      // Arrange: configure the first patient search
      // to fail with HTTP 500.
      mockPatientService.searchPatients.mockReturnValueOnce(
        throwError(() => ({ status: 500 }))
      );

      // Create a synthetic patient for the second search.
      const smithPatients: PatientResponse[] = [
        {
          nhsNumber: '9999999992',
          firstName: 'Test',
          lastName: 'Smith'
        }
      ];

      // Configure the second search to succeed.
      mockPatientService.searchPatients.mockReturnValueOnce(
        of(smithPatients)
      );

      // Act: perform the first search.
      component.lastName = 'Williams';
      component.searchPatients();

      // Assert: the first search failed.
      expect(component.errorMessage()).toBe(
        'An error occurred while searching for patients.'
      );

      expect(component.hasSearched()).toBe(false);

      // Act: perform a second search.
      component.lastName = 'Smith';
      component.searchPatients();

      // Assert: the previous error was cleared.
      expect(component.errorMessage()).toBeNull();

      // Assert: the second search returned the Smith patient.
      expect(component.patients()).toEqual(smithPatients);

      // Assert: the second search completed successfully.
      expect(component.hasSearched()).toBe(true);

      // Assert: loading has finished.
      expect(component.isLoading()).toBe(false);

      // Assert: the patient service was called twice.
      expect(
        mockPatientService.searchPatients
      ).toHaveBeenCalledTimes(2);
    });

});
