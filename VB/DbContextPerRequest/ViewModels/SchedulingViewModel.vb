Imports System
Imports System.Collections.Generic
Imports System.Data.Entity
Imports System.Linq
Imports System.Linq.Expressions
Imports System.Threading.Tasks
Imports DevExpress.Mvvm.Native
Imports DevExpress.Xpf.Scheduling
Imports DXSample.Data

Namespace DXSample.ViewModels
    Public Class SchedulingViewModel
        Public Sub New()
            Using dbContext = New SchedulingContext()
                Resources = dbContext.ResourceEntities.ToList()
            End Using
        End Sub

        Public Overridable Property Resources As List(Of ResourceEntity)

        Public Sub CreateSourceObject(ByVal args As CreateSourceObjectEventArgs)
            If args.ItemType = ItemType.AppointmentItem Then args.Instance = New AppointmentEntity()
        End Sub

        Public Sub FetchAppointments(ByVal args As FetchDataEventArgs)
            args.AsyncResult = FetchAppointmentsAsync(args.GetFetchExpression(Of AppointmentEntity)())
        End Sub

        Private Shared Async Function FetchAppointmentsAsync(ByVal fetchExpression As Expression(Of Func(Of AppointmentEntity, Boolean))) As Task(Of Object())
            ' The context should not be disposed until the query is completed.
            Using dbContext = New SchedulingContext()
                Dim res = dbContext.AppointmentEntities.Where(fetchExpression)
                Return Await QueryableExtensions.ToArrayAsync(Of Object)(res)
            End Using
        End Function

        Public Sub ProcessChanges(ByVal args As AppointmentCRUDEventArgs)
            Using dbContext = New SchedulingContext()
                dbContext.AppointmentEntities.AddRange(args.AddToSource.[Select](Function(x) CType(x.SourceObject, AppointmentEntity)))
                Dim updatedAppts = args.UpdateInSource.[Select](Function(x) CType(x.SourceObject, AppointmentEntity))
                Dim updatedApptIds = updatedAppts.[Select](Function(x) x.Id).ToArray()
                Dim apptsToUpdate = dbContext.AppointmentEntities.Where(Function(x) updatedApptIds.Contains(x.Id)).ToArray()

                For Each appt In updatedAppts
                    AppointmentEntityHelper.CopyProperties(appt, apptsToUpdate.First(Function(x) x.Id = appt.Id))
                Next

                Dim deletedApptIds = args.DeleteFromSource.[Select](Function(x) (CType(x.SourceObject, AppointmentEntity)).Id).ToArray()
                Dim apptsToDelete = dbContext.AppointmentEntities.Where(Function(x) deletedApptIds.Contains(x.Id)).ToArray()
                dbContext.AppointmentEntities.RemoveRange(apptsToDelete)
                dbContext.SaveChanges()
            End Using
        End Sub
    End Class
End Namespace
