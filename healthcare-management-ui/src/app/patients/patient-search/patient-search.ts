import { Component, inject, signal, DestroyRef } from '@angular/core';
import { FormsModule } from '@angular/forms';

// Handles patient search HTTP requests.
import { Patient } from '../../services/patient';

// Obtains a JWT from our development-only endpoint.
import { DevAuth } from '../../services/dev-auth';
import { PatientResponse } from '../../models/patient-response';
// RxJS operator used to sequence dependent
// asynchronous HTTP requests.
import { catchError, EMPTY, finalize, Subject, switchMap } from 'rxjs';
// Automatically cleans up an Observable subscription
// when the Angular component is destroyed.
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';



@Component({
  imports: [FormsModule],
  selector: 'app-patient-search',
  styleUrl: './patient-search.css',
  templateUrl: './patient-search.html',
})
export class PatientSearch {

  // Angular supplies both services through dependency injection.
  private readonly patientService = inject(Patient);
  private readonly devAuth = inject(DevAuth);
  // Provides access to the component's destruction lifecycle.
  //
  // We will use this with takeUntilDestroyed() so that
  // the shared search subscription is automatically
  // cleaned up when Angular destroys this component.
  private readonly destroyRef = inject(DestroyRef);

  // Receives surnames submitted by the Search button.
  //
  // Subject<string> means each emitted value must be a string.
  //
  // Later, switchMap will use this shared stream to cancel
  // the previous search when a new surname is submitted.
  private readonly searchRequests = new Subject<string>();


  constructor() {
      // Activate the shared RxJS patient search pipeline
      // when Angular creates this component.
      this.configureSearchPipeline();
  }



  // Holds the surname entered by the user.
  lastName: string = '';

    /**
   * Reactive collection of patient records.
   *
   * Initially contains an empty array.
   *
   * When the API returns patient records,
   * updating this Signal notifies Angular
   * that the template may need refreshing.
   */
  patients = signal<PatientResponse[]>([]);

    /**
   * Tracks whether a patient search has completed
   * successfully.
   *
   * false:
   * No successful search has completed yet.
   *
   * true:
   * The API has returned a patient collection,
   * even if that collection is empty.
   */
  // Signals notify Angular when their values change.
  hasSearched = signal(false);

    /**
   * Stores an error message for the user interface.
   *
   * null:
   * No error message needs to be displayed.
   *
   * string:
   * An error has occurred and the message
   * should be displayed in the HTML template.
   */
  errorMessage = signal<string | null>(null);
  /**
   * Tracks whether a patient search is currently in progress.
   *
   * true:
   * Angular is waiting for the development JWT
   * or the authenticated patient search response.
   *
   * false:
   * No patient search is currently in progress.
   *
   * The HTML template will read this Signal
   * to display a loading message.
   */
  isLoading = signal(false);

  // Configures one shared subscription for all patient searches.
  //
  // Each surname emitted by searchRequests enters this pipeline.
  //
  // switchMap cancels the previous HTTP request sequence
  // when a newer surname is emitted.
  // Configures one shared subscription for all patient searches.
  private configureSearchPipeline(): void {

    this.searchRequests
      .pipe(

        // A new surname cancels the previous HTTP sequence.
        switchMap((surname) => {

           // The previous search has now been cancelled
            // by switchMap, including its finalize callback.
            //
            // Mark this new search as loading.
            // This prevents an older search from clearing
            // the loading state of the newer search.
            this.isLoading.set(true);

          // First HTTP request: obtain the development JWT.
          return this.devAuth.getDevelopmentToken().pipe(

            // Handle development JWT request failures.
            catchError((error) => {
              console.error(
                'Development token request failed:',
                error
              );

              this.errorMessage.set(
                'Unable to authenticate. Please try again.'
              );

              // End this attempt without ending the shared stream.
              return EMPTY;
            }),

            // A successful JWT response starts the patient search.
            switchMap((tokenResponse) => {

              console.log('Development token received.');

              // Second HTTP request: authenticated patient search.
              return this.patientService.searchPatients(
                surname,
                tokenResponse.access_token
              ).pipe(

                // Handle patient search failures separately.
                catchError((error) => {
                  console.error('Patient search failed:', error);

                  if (error.status === 401) {
                    this.errorMessage.set(
                      'Authentication failed. Unable to search for patients.'
                    );
                  } else {
                    this.errorMessage.set(
                      'An error occurred while searching for patients.'
                    );
                  }

                  return EMPTY;
                })
              );
            }),


            // This callback runs when this search attempt ends.
            //
            // It covers:
            // 1. Successful patient search completion.
            // 2. Authentication or patient search failure.
            // 3. Cancellation when a newer surname is submitted.
            //
            // finalize belongs inside the outer switchMap
            // so it applies to each individual search attempt.
            finalize(() => {
              this.isLoading.set(false);
            })
          );
        }),



        // Clean up when Angular destroys the component.
        takeUntilDestroyed(this.destroyRef)

      )
      .subscribe({
        next: (patients) => {

          // Update the Angular Signals after a successful search.
          this.patients.set(patients);
          this.hasSearched.set(true);

          console.log('Patients returned:', patients);
        }
      });
  }

    // Called when the user clicks the Search button.
  searchPatients(): void {

    // Remove leading and trailing whitespace
    // from the surname entered by the user.
    const surname = this.lastName.trim();

    // Do not send a search request if the surname is empty.
    if (!surname) {
      console.log('Please enter a surname.');
      return;
    }

    // Hide the results from the previous search.
    this.hasSearched.set(false);

    // Clear the previous patient results.
    this.patients.set([]);

    // Clear any previous error message.
    this.errorMessage.set(null);



    // Send the surname in to our shared RxJS subject
    this.searchRequests.next(surname);
  }
}