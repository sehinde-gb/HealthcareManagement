import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
// Import the TypeScript representation of our C# DTO.
import { PatientResponse } from '../models/patient-response';

@Injectable({
  providedIn: 'root',
})
export class Patient {

  // Angular supplies HttpClient through dependency injection.
  private readonly http = inject(HttpClient);

  /**
   * Searches for patients by surname.
   *
   * lastName:
   * The surname entered by the user.
   *
   * accessToken:
   * A JWT previously obtained from the development
   * authentication service.
   */

  searchPatients(
    lastName: string,
    accessToken: string): Observable<PatientResponse[]> {

    // The development proxy forwards this request
    // to the ASP.NET Core API.
    const url = '/api/patients/search';

     // Include the JWT in the Authorization header.
     // ASP.NET core will validate this token.
     const headers = new HttpHeaders({
        Authorization: `Bearer ${accessToken}`
     });

    // Prepare the authenticated HTTP GET request.
    return this.http.get<PatientResponse[]>(url, {
        params: { lastName},
        headers: headers
    });
  }

}
