import { Routes } from '@angular/router';

// Import the patient search component that Angular CLI generated.
import { PatientSearch } from './patients/patient-search/patient-search';

export const routes: Routes = [
  {
    // The browser URL will be /patients/search.
    path: 'patients/search',

    // Angular displays this component inside <router-outlet />.
    component: PatientSearch,
  },
];
