using System.Net;
using System.Security.Claims;
using System.Text.Json;
using AutoFixture;
using EPR.Common.Authorization.Models;
using FrontendAccountManagement.Core.Addresses;
using FrontendAccountManagement.Core.Enums;
using FrontendAccountManagement.Core.Models;
using FrontendAccountManagement.Core.Models.CompaniesHouse;
using FrontendAccountManagement.Core.Sessions;
using FrontendAccountManagement.Web.Configs;
using FrontendAccountManagement.Web.Constants;
using FrontendAccountManagement.Web.Constants.Enums;
using FrontendAccountManagement.Web.Controllers.AccountManagement;
using FrontendAccountManagement.Web.Controllers.Errors;
using FrontendAccountManagement.Web.ViewModels.AccountManagement;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Organisation = EPR.Common.Authorization.Models.Organisation;
using ServiceRole = FrontendAccountManagement.Core.Enums.ServiceRole;

namespace FrontendAccountManagement.Web.UnitTests.Controllers.AccountManagement;

[TestClass]
public class AccountManagementTests : AccountManagementTestBase
{
    private const string ViewName = "ManageAccount";
    private const string FirstName = "Test First Name";
    private const string LastName = "Test Last Name";
    private const string Telephone = "07545822431";

    private const string JobTitle = "Test Job Title";
    private const string OrganisationName = "Test Organization Name";
    private const string OrganisationType = "Companies House Company";

    private const string SubBuildingName = "Unit 5";
    private const string BuildingNumber = "10";
    private const string BuildingName = "Building";
    private const string Street = "A Street";
    private const string Town = "A Town";
    private const string County = "County";
    private const string Postcode = "AB1 1BA";

    private const string RoleInOrganisation = "Admin";
    private const int ServiceRoleId = 1;
    private const string ServiceRoleKey = "Approved.Admin";

    private const string AmendedUserDetailsKey = "AmendedUserDetails";


    [TestInitialize]
    public void Setup()
    {
        SetupBase();
    }

    [TestMethod]
    public async Task GivenOnManageAccountPage_WhenManageAccountHttpGetCalled_WithNoJourneyPathSet_ThenShowManageAccountPage()
    {
        // Arrange
        SetupUserData(string.Empty);

        // Act
        var result = await SystemUnderTest.ManageAccount(new ManageAccountViewModel()) as ViewResult;

        // Assert
        result.Should().BeOfType<ViewResult>();
        result.ViewName.Should().Be(ViewName);
        SessionManagerMock.Verify(x => x.SaveSessionAsync(It.IsAny<ISession>(), It.IsAny<JourneySession>()), Times.Once);
    }

    [TestMethod]
    public async Task GivenOnManageAccountPage_WhenDeploymentRoleIsRegulator_WithRegulatorAdminServiceRole_ThenShowManageAccountPage()
    {
        // Arrange
        var mockUserData = new UserData
        {
            FirstName = FirstName,
            LastName = LastName,
            Telephone = Telephone,
            IsChangeRequestPending = true,
            ServiceRole = Core.Enums.ServiceRole.RegulatorAdmin.ToString(),
            ServiceRoleId = (int)Core.Enums.ServiceRole.RegulatorAdmin,
            RoleInOrganisation = PersonRole.Admin.ToString(),
            Organisations = new List<Organisation>
            {
                new Organisation()
            }   
        };

        SetupBase(
            deploymentRole: DeploymentRoleOptions.RegulatorRoleValue,
            userServiceRoleId: (int)Core.Enums.ServiceRole.RegulatorAdmin,
            userData: mockUserData);

        // Act
        var result = await SystemUnderTest.ManageAccount(new ManageAccountViewModel()) as ViewResult;

        // Assert
        result.Should().BeOfType<ViewResult>();
        result.ViewName.Should().Be(ViewName);
        SessionManagerMock.Verify(x => x.SaveSessionAsync(It.IsAny<ISession>(), It.IsAny<JourneySession>()), Times.Once);
        result.ViewData.Should().ContainKey("CustomBackLinkToDisplay");
        result.ViewData["CustomBackLinkToDisplay"].Should().Be("/back/to/home");
    }

    [TestMethod]
    public async Task GivenOnManageAccountPage_WhenDeploymentRoleIsRegulator_WithInvalidServiceRole_ThenReturnForbidden()
    {
        // Arrange
        var mockUserData = new UserData
        {
            FirstName = FirstName,
            LastName = LastName,
            Telephone = Telephone,
            IsChangeRequestPending = true,
            ServiceRole = Core.Enums.ServiceRole.RegulatorBasic.ToString(),
            ServiceRoleId = (int)Core.Enums.ServiceRole.RegulatorBasic,
            RoleInOrganisation = PersonRole.Employee.ToString(),
            Organisations = new List<Organisation>
            {
                new Organisation()
            }
        };

        SetupBase(
            deploymentRole: DeploymentRoleOptions.RegulatorRoleValue,
            userServiceRoleId: (int)Core.Enums.ServiceRole.RegulatorBasic,
            userData: mockUserData);

        // Act
        var result = await SystemUnderTest.ManageAccount(new ManageAccountViewModel());

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = (RedirectToActionResult)result;

        redirectResult.ControllerName.Should().Be(nameof(ErrorController.Error));
        redirectResult.ActionName.Should().Be(PagePath.Error);
        redirectResult.RouteValues.Should().ContainKey("statusCode");
        redirectResult.RouteValues["statusCode"].Should().Be((int)HttpStatusCode.Forbidden);
    }

    [TestMethod]
    public async Task GivenOnManageAccountPage_WhenDeploymentRoleIsNotRegulator_WithRegulatorAdminServiceRole_ThenReturnForbidden()
    {
        // Arrange
        var mockUserData = new UserData
        {
            FirstName = FirstName,
            LastName = LastName,
            Telephone = Telephone,
            IsChangeRequestPending = true,
            ServiceRole = Core.Enums.ServiceRole.RegulatorBasic.ToString(),
            ServiceRoleId = (int)Core.Enums.ServiceRole.RegulatorBasic,
            RoleInOrganisation = PersonRole.Employee.ToString(),
            Organisations = new List<Organisation>
            {
                new Organisation()
            }
        };


        SessionManagerMock.Setup(sm => sm.GetSessionAsync(It.IsAny<ISession>()))
            .ReturnsAsync(new JourneySession
            {
                UserData = mockUserData
            });

        SetupBase(
            deploymentRole: string.Empty,
            userServiceRoleId: (int)Core.Enums.ServiceRole.RegulatorAdmin,
            userData: mockUserData);

      

        // Act
        var result = await SystemUnderTest.ManageAccount(new ManageAccountViewModel());

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = (RedirectToActionResult)result;

        redirectResult.ControllerName.Should().Be(nameof(ErrorController.Error));
        redirectResult.ActionName.Should().Be(PagePath.Error);
        redirectResult.RouteValues.Should().ContainKey("statusCode");
        redirectResult.RouteValues["statusCode"].Should().Be((int)HttpStatusCode.Forbidden);
    }

    [TestMethod]
    public async Task GivenOnManageAccountPage_WhenManageAccountHttpGetCalled_WithRemoveUserStatusNotNull_ThenShowManageAccountPage()
    {
        // Arrange
        SetupUserData(string.Empty);

        RemoveUserJourneyModel userDetails = new() { FirstName = "An", LastName = "Test" };
        AccountManagementSession removeUserAccount = new() { RemoveUserStatus = 0, RemoveUserJourney = userDetails };
        SessionManagerMock.Setup(sm => sm.GetSessionAsync(It.IsAny<ISession>()))
           .Returns(Task.FromResult(new JourneySession { AccountManagementSession = removeUserAccount }));

        // Act
        var result = await SystemUnderTest.ManageAccount(new ManageAccountViewModel()) as ViewResult;

        // Assert
        result.Should().BeOfType<ViewResult>();
        result.ViewName.Should().Be(ViewName);
        SessionManagerMock.Verify(x => x.SaveSessionAsync(It.IsAny<ISession>(), It.IsAny<JourneySession>()), Times.Once);
    }

    [TestMethod]
    public async Task GivenOnManageAccountPage_WhenManageAccountHttpGetCalled_WithAddUserStatusNotNull_ThenShowManageAccountPage()
    {
        // Arrange
        SetupUserData(string.Empty);

        AddUserJourneyModel userDetails = new() { Email = "an.other@test.com", UserRole = "Test" };
        AccountManagementSession addUserAccount = new()
        {
            AddUserStatus = EndpointResponseStatus.Fail,
            AddUserJourney = userDetails,
            InviteeEmailAddress = userDetails.Email
        };
        SessionManagerMock.Setup(sm => sm.GetSessionAsync(It.IsAny<ISession>()))
           .Returns(Task.FromResult(new JourneySession { AccountManagementSession = addUserAccount }));
        // Act
        var result = await SystemUnderTest.ManageAccount(new ManageAccountViewModel()) as ViewResult;

        // Assert
        result.Should().BeOfType<ViewResult>();
        result.ViewName.Should().Be(ViewName);

        var model = result.Model.Should().BeOfType<ManageAccountViewModel>().Subject;
        model.InviteStatus.Should().Be(EndpointResponseStatus.Fail);
        model.InvitedUserEmail.Should().Be(userDetails.Email);

        addUserAccount.AddUserStatus.Should().BeNull();
        addUserAccount.InviteeEmailAddress.Should().BeNull();
        SessionManagerMock.Verify(x => x.SaveSessionAsync(It.IsAny<ISession>(), It.IsAny<JourneySession>()), Times.Once);
    }

    [TestMethod]
    public async Task GivenOnManageAccountPage_WhenRemoveTeamMemberConfirmationCalled_ThenShowManageAccountPage()
    {
        // Arrange      
        RemoveTeamMemberConfirmationViewModel teamMember = new();
        var userData = new UserData()
        {
            FirstName = "FName",
            LastName = "LName",
            Organisations = new List<Organisation>()
            {
                new()
                {
                    Id = Guid.NewGuid()
                }
            }
        };

        SetupBase(userData);

        SystemUnderTest.ModelState.AddModelError("key", "error message");

        // Act
        var result = await SystemUnderTest.RemoveTeamMemberConfirmation(teamMember) as ViewResult;

        // Assert
        result.Should().BeOfType<ViewResult>();
        result.ViewName.Should().Be(null);
    }

    [TestMethod]
    public async Task GivenOnManageAccountPage_WhenManageAccountHttpGetCalled_ThenManageAccountViewModelReturnedWithAdditionalFieldsToDisplay()
    {
        // Arrange
        var userData = SetupUserData(string.Empty);

        SetupBase(userData: userData);

        // Act
        var result = await SystemUnderTest.ManageAccount(new ManageAccountViewModel()) as ViewResult;
        var model = result.Model as ManageAccountViewModel;

        // Assert
        result.Should().BeOfType<ViewResult>();
        result.ViewName.Should().Be(ViewName);
        SessionManagerMock.Verify(x => x.SaveSessionAsync(It.IsAny<ISession>(), It.IsAny<JourneySession>()), Times.Once);

        Assert.AreEqual(string.Format("{0} {1}", FirstName, LastName), model.UserName);
        Assert.AreEqual(JobTitle, model.JobTitle);
        Assert.AreEqual(Telephone, model.Telephone);
        Assert.AreEqual(OrganisationName, model.CompanyName);
        Assert.AreEqual($"{SubBuildingName}, {BuildingNumber}, {BuildingName}, {Street}, {Town}, {County}, {Postcode}", model.OrganisationAddress);
        Assert.AreEqual(OrganisationType, model.OrganisationType);
        Assert.AreEqual(ServiceRoleKey, model.ServiceRoleKey);
    }

    [TestMethod]
    public async Task GivenOnManageAccountPage_WhenAccountManagementSessionIsPopulated_ThenShouldResetAccountManagementSession()
    {
        // Arrange
        var userData = SetupUserData(string.Empty);

        var accountManagementSession =
            new AccountManagementSession
            {
                IsUpdateCompanyName = true,
                IsUpdateCompanyAddress = true,
                OrganisationName = "UNEXPECTED",
                OrganisationType = "UNEXPECTED",
                BusinessAddress = new Address { Postcode = "UNEXPECTED" }
            };

        SessionManagerMock.Setup(sm => sm.GetSessionAsync(It.IsAny<ISession>()))
            .ReturnsAsync(new JourneySession { AccountManagementSession = accountManagementSession });

        // Act
        await SystemUnderTest.ManageAccount(new ManageAccountViewModel());

        // Assert
        accountManagementSession.IsUpdateCompanyName.Should().BeNull();
        accountManagementSession.IsUpdateCompanyAddress.Should().BeNull();
        accountManagementSession.OrganisationName.Should().Be(userData.Organisations[0].Name);
        accountManagementSession.OrganisationType.Should().Be(userData.Organisations[0].OrganisationType);
        accountManagementSession.BusinessAddress.Postcode.Should().Be(userData.Organisations[0].Postcode);
    }

    [TestMethod]
    public async Task GivenOnEditUserDetailsPage_WhenIsChangeRequestPending_RedirectsToActionForbidden()
    {
        // Arrange
        var userData = new UserData
        {
            FirstName = FirstName,
            LastName = LastName,
            Telephone = Telephone,
            IsChangeRequestPending = true,
            ServiceRoleId = ServiceRoleId,
            RoleInOrganisation = RoleInOrganisation,
            Organisations = new List<Organisation>
            {
                new Organisation()
                {
                    Name = OrganisationName,
                    OrganisationType = OrganisationType,
                    //AddressLine1 = BuildingNumber,
                    //AddressLine2 = BuildingName,
                    //AddressLine3 = Street,
                    //AddressLine4 = Town,
                    //AddressLine5 = County,
                    Postcode = Postcode
                }
            }
        };
        SetupBase(userData: userData);
        // Act
        var result = await SystemUnderTest.EditUserDetails();
        // Assert
        var redirectResult = result as RedirectToActionResult;
        Assert.IsNotNull(redirectResult);
        Assert.AreEqual(nameof(ErrorController.Error).ToLower(), redirectResult.ActionName);
        Assert.AreEqual("Error", redirectResult.ControllerName);
        Assert.AreEqual((int)HttpStatusCode.Forbidden, redirectResult.RouteValues["statusCode"]);
    }

    [TestMethod]
    public async Task GivenOnEditUserDetailsPage_WhenRequested_TheShowUserDetails()
    {
        // Arrange
        SetupUserData(string.Empty);

        // Act
        var result = await SystemUnderTest.EditUserDetails();

        // Assert
        result.Should().BeOfType<ViewResult>();

        var viewResult = result as ViewResult;
        viewResult.ViewName.Should().Be(null);

        SessionManagerMock.Verify(m => m.GetSessionAsync(It.IsAny<ISession>()), Times.Once);
        AutoMapperMock.Verify(m => m.Map<EditUserDetailsViewModel>(It.IsAny<UserData>()), Times.Once);
    }

    [TestMethod]
    public async Task GivenOnEditUserDetailsPage_WhenUserAccountIsNull_LogsInformation()
    {
        // Arrange
        SetupUserData(null);
        SetupBase(
            deploymentRole: DeploymentRoleOptions.RegulatorRoleValue,
            userServiceRoleId: (int)Core.Enums.ServiceRole.RegulatorAdmin,
            userData: null);
        FacadeServiceMock.Setup(s => s.GetUserAccount()).ReturnsAsync((UserAccountDto?)null);

        // Act
        await SystemUnderTest.ManageAccount(new ManageAccountViewModel());
        // Assert
        LoggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("User authenticated but account could not be found")),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

    }

    [TestMethod]
    public async Task GivenOnEditUserDetailsPage_WhenPageSubbmitedWithValidData_RedirectsToNextPage()
    {
        // Arrange
        var editUserDetailsViewModel = new EditUserDetailsViewModel
        {
            FirstName = "FirstName",
            LastName = "LastName",
            OriginalJobTitle = "Job",
            JobTitle = "Job",
            OriginalTelephone = "Telephone",
            Telephone = "Telepohne"
        };

        // Act
        var result = await SystemUnderTest.EditUserDetails(editUserDetailsViewModel);

        // Assert
        var viewResult = result as RedirectToActionResult;
        Assert.IsNotNull(viewResult);
    }

    [TestMethod]
    [DataRow("JobTitle")]
    [DataRow("Telephone")]
    public async Task GivenOnEditUserDetailsPage_WhenPageSubbmitedWithInvalidData_ReturnsOriginalPage(string fieldValidationError)
    {
        // Arrange
        if (fieldValidationError == "JobTitle")
        {
            SystemUnderTest.ModelState.AddModelError("JobTitle", "JobTitle is missing");
        }
        else
        {
            SystemUnderTest.ModelState.AddModelError("Telephone", "JobTitle is missing");
        }

        var editUserDetailsViewModel = new EditUserDetailsViewModel
        {
            FirstName = "FirstName",
            LastName = "LastName",
            OriginalJobTitle = "Job",
            JobTitle = "Job",
            OriginalTelephone = "Telephone",
            Telephone = "Telepohne"
        };

        // Act
        var result = await SystemUnderTest.EditUserDetails(editUserDetailsViewModel) as ViewResult;

        Assert.IsNotNull(result);
        Assert.IsTrue(string.IsNullOrWhiteSpace(result.ViewName));
        Assert.AreSame(editUserDetailsViewModel, result.Model);
    }

    [TestMethod]
    [DataRow("JobTitle")]
    [DataRow("Telephone")]
    public async Task GivenOnEditUserDetailsPage_WhenPageSubbmitedWithInvalidDataAndNoOriginalValues_RedirectsToNextPage(string fieldValidationError)
    {
        // Arrange
        if (fieldValidationError == "JobTitle")
        {
            SystemUnderTest.ModelState.AddModelError("JobTitle", "JobTitle is missing");
        }
        else
        {
            SystemUnderTest.ModelState.AddModelError("Telephone", "JobTitle is missing");
        }

        var editUserDetailsViewModel = new EditUserDetailsViewModel
        {
            FirstName = "FirstName",
            LastName = "LastName",
            JobTitle = "Job",
            Telephone = "Telepohne"
        };

        // Act
        var result = await SystemUnderTest.EditUserDetails(editUserDetailsViewModel);

        // assert
        var viewResult = result as RedirectToActionResult;
        Assert.IsNotNull(viewResult);
    }

    /// <summary>
    /// Test that if there are user details already stored in temp data (i.e. the user has entered new details, proceded to the next
    /// page, then clicked back to return to this one), the stored details are overwritten with whichever details
    /// they've changed this time.
    /// </summary>
    [TestMethod]
    public async Task EditUserDetailsPost_NewUserDetailsAlreadySet()
    {
        // Arrange
        var previousNewDetails = new EditUserDetailsViewModel
        {
            FirstName = "Previous first name",
            LastName = "Previous last name",
            JobTitle = "Previous job",
            Telephone = "Previous telephone number"
        };
        SystemUnderTest.TempData.Add("NewUserDetails", JsonSerializer.Serialize(previousNewDetails));

        var newNewDetails = new EditUserDetailsViewModel
        {
            FirstName = "New first name",
            LastName = "New last name",
            JobTitle = "New job",
            Telephone = "New telephone number"
        };

        // Check the initial state of the temp data is correct before we act.
        Assert.AreEqual(previousNewDetails, DeserialiseUserDetailsJson(SystemUnderTest.TempData["NewUserDetails"]));


        // Act
        await SystemUnderTest.EditUserDetails(newNewDetails);

        // Assert
        Assert.AreEqual(newNewDetails, DeserialiseUserDetailsJson(SystemUnderTest.TempData["NewUserDetails"]));
    }

    /// <summary>
    /// Parses the user details from the temp data back to an object.
    /// </summary>
    private static EditUserDetailsViewModel DeserialiseUserDetailsJson(object json)
    {
        var stream = new MemoryStream();
        var writer = new StreamWriter(stream);
        writer.Write(json);
        writer.Flush();
        stream.Position = 0;
        return (EditUserDetailsViewModel)JsonSerializer.Deserialize(stream, typeof(EditUserDetailsViewModel));
    }

    [TestMethod]
    [DataRow("Approved Person")]
    [DataRow("Delegated Person")]
    public async Task GetCheckCompaniesHouseDetails_AllowedPerson_ReturnedPageAsExpected(string serviceRole)
    {
        // Arrange
        SetupUserData(serviceRole);

        var viewModel = new CheckYourOrganisationDetailsViewModel();

        TempDataDictionary["CheckYourOrganisationDetails"] =
            JsonSerializer.Serialize(viewModel);

        // Act
        var result = await SystemUnderTest.CheckCompaniesHouseDetails() as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.IsTrue(string.IsNullOrWhiteSpace(result.ViewName));
        Assert.IsInstanceOfType<CheckYourOrganisationDetailsViewModel>(result.Model);
    }

    [TestMethod]
    public async Task GetCheckCompaniesHouseDetails_DisallowedPerson_ReturnedPageAsExpected()
    {
        // arrange
        SetupUserData(string.Empty);

        // act
        var result = await SystemUnderTest.CheckCompaniesHouseDetails() as UnauthorizedResult;

        // assert
        Assert.IsNotNull(result);
    }

    [TestMethod]
    [DataRow("Approved Person")]
    [DataRow("Delegated Person")]
    public async Task PostCheckCompaniesHouseDetails_ValidParameters_RequestsToSaveData(string serviceRole)
    {
        // Arrange
        var userData = SetupUserData(serviceRole);
        SessionManagerMock.Setup(sm => sm.GetSessionAsync(It.IsAny<ISession>()))
            .Returns(Task.FromResult(
                new JourneySession
                {
                    UserData = userData,
                    CompaniesHouseSession = new CompaniesHouseSession
                    {
                        CompaniesHouseData = new CompaniesHouseResponse
                        {
                            Organisation = new OrganisationDto
                            { }
                        }
                    }
                }));

        var organisationId = Guid.NewGuid();
        var viewModel = new CheckYourOrganisationDetailsViewModel
        {
            OrganisationId = organisationId,
            UkNation = UkNation.NorthernIreland
        };

        FacadeServiceMock.Setup(s => s.GetUserAccount()).ReturnsAsync(
            new UserAccountDto
            {
                User = new UserData()
            });


        // Act
        var result = await SystemUnderTest.CheckCompaniesHouseDetails(viewModel) as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);

        ClaimsExtensionsWrapperMock.Verify(s =>
            s.UpdateUserDataClaimsAndSignInAsync(
                It.IsAny<UserData>()),
            Times.Once);
        FacadeServiceMock.Verify(s =>
            s.UpdateOrganisationDetails(
                organisationId,
                It.IsAny<OrganisationUpdateDto>()),
            Times.Once);
    }

    [TestMethod]
    [DataRow("Approved Person")]
    [DataRow("Delegated Person")]
    public async Task PostCheckCompaniesHouseDetails_InvalidModelState_ReturnsOriginalView(string serviceRole)
    {
        // Arrange
        SetupUserData(serviceRole);

        SystemUnderTest.ModelState.AddModelError("Error", "Error");
        var viewModel = new CheckYourOrganisationDetailsViewModel();

        // Act
        var result = await SystemUnderTest.CheckCompaniesHouseDetails(viewModel) as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.IsInstanceOfType<CheckYourOrganisationDetailsViewModel>(result.Model);
    }

    [TestMethod]
    public async Task GivenOnCompanyDetailsHaveNotChangedPage_ForAnApprovedPerson_WhenRequested_ThenShowView()
    {
        // Arrange
        SetupUserData("Approved Person");

        // Act
        var result = await SystemUnderTest.CompanyDetailsHaveNotChanged();

        // Assert
        result.Should().BeOfType<ViewResult>();

        var viewResult = result as ViewResult;
        viewResult.ViewName.Should().Be(null);

        SessionManagerMock.Verify(m => m.GetSessionAsync(It.IsAny<ISession>()), Times.Once);
    }

    [TestMethod]
    public async Task GivenOnCompanyDetailsHaveNotChangedPage_ForADelegatedPerson_WhenRequested_ThenShowView()
    {
        // Arrange
        SetupUserData("Delegated Person");

        // Act
        var result = await SystemUnderTest.CompanyDetailsHaveNotChanged();

        // Assert
        result.Should().BeOfType<ViewResult>();

        var viewResult = result as ViewResult;
        viewResult.ViewName.Should().Be(null);

        SessionManagerMock.Verify(m => m.GetSessionAsync(It.IsAny<ISession>()), Times.Once);
    }

    [TestMethod]
    public async Task GivenOnCompanyDetailsHaveNotChangedPage_ForAnUnauthorisedPerson_WhenRequested_ReturnUnauthroised()
    {
        // Arrange
        SetupUserData("Unauthorised person");

        var companiesHouseData = new CompaniesHouseResponse();

        FacadeServiceMock.Setup(s => s.GetCompaniesHouseResponseAsync("123456")).ReturnsAsync(companiesHouseData);

        // Act
        var result = await SystemUnderTest.CompanyDetailsHaveNotChanged();

        // Assert
        result.Should().BeOfType<UnauthorizedResult>();
        SessionManagerMock.Verify(m => m.GetSessionAsync(It.IsAny<ISession>()), Times.Never);
    }

    [TestMethod]
    public async Task CompanyDetailsHaveNotChangedPage_ShouldDisplayPageNotFound_WhenUserIsBasicEmployee()
    {
        // Arrange
        var userData = new UserData
        {
            ServiceRole = Core.Enums.ServiceRole.Basic.ToString(),
            ServiceRoleId = 3,
            RoleInOrganisation = PersonRole.Employee.ToString(),
        };

        SetupBase(userData);

        // Act
        var result = await SystemUnderTest.CompanyDetailsHaveNotChanged();

        // Assert
        result.Should().BeOfType<NotFoundResult>();
        SessionManagerMock.Verify(m => m.GetSessionAsync(It.IsAny<ISession>()), Times.Never);
    }

    [TestMethod]
    public async Task CompanyDetailsHaveNotChangedPage_ShouldDisplayPageNotFound_WhenUserIsBasicAdmin()
    {
        // Arrange
        var userData = new UserData
        {
            ServiceRole = Core.Enums.ServiceRole.Basic.ToString(),
            ServiceRoleId = 3,
            RoleInOrganisation = PersonRole.Admin.ToString(),
        };

        SetupBase(userData);

        // Act
        var result = await SystemUnderTest.CompanyDetailsHaveNotChanged();

        // Assert
        result.Should().BeOfType<NotFoundResult>();
        SessionManagerMock.Verify(m => m.GetSessionAsync(It.IsAny<ISession>()), Times.Never);
    }

    [TestMethod]
    public async Task CheckCompaniesHouseDetails_ShouldDisplayPageNotFound_WhenUserIsBasicEmployee()
    {
        // Arrange
        var userData = new UserData
        {
            ServiceRole = Core.Enums.ServiceRole.Basic.ToString(),
            ServiceRoleId = 3,
            RoleInOrganisation = PersonRole.Employee.ToString(),
        };

        SetupBase(userData);

        // Act
        var result = await SystemUnderTest.CheckCompaniesHouseDetails();

        // Assert
        result.Should().BeOfType<NotFoundResult>();
        SessionManagerMock.Verify(m => m.GetSessionAsync(It.IsAny<ISession>()), Times.Once);
    }

    [TestMethod]
    public async Task CheckCompaniesHouseDetails_ShouldDisplayPageNotFound_WhenUserIsBasicAdmin()
    {
        // Arrange
        var userData = new UserData
        {
            ServiceRole = Core.Enums.ServiceRole.Basic.ToString(),
            ServiceRoleId = 3,
            RoleInOrganisation = PersonRole.Admin.ToString(),
        };

        SetupBase(userData);

        // Act
        var result = await SystemUnderTest.CheckCompaniesHouseDetails();

        // Assert
        result.Should().BeOfType<NotFoundResult>();
        SessionManagerMock.Verify(m => m.GetSessionAsync(It.IsAny<ISession>()), Times.Once);
    }

    [TestMethod]
    public async Task CheckCompaniesHouseDetails_ShouldThrowInvalidOperationException_WhenRoleInOrganisationIsNullOrEmpty()
    {
        // Arrange
        var userData = new UserData
        {
            ServiceRole = Core.Enums.ServiceRole.Basic.ToString(),
            ServiceRoleId = 3,
            RoleInOrganisation = null,
        };

        Exception result = null;

        SetupBase(userData);

        // Act
        try
        {
            await SystemUnderTest.CheckCompaniesHouseDetails();
        }
        catch (Exception ex)
        {
            result = ex;
        }

        // Assert
        result.Should().BeOfType<InvalidOperationException>();
        SessionManagerMock.Verify(m => m.GetSessionAsync(It.IsAny<ISession>()), Times.Once);
    }

    [TestMethod]
    public async Task CheckCompaniesHouseDetails_ShouldThrowInvalidOperationException_WhenServiceRoleIdIsDefault()
    {
        // Arrange
        var userData = new UserData
        {
            ServiceRole = Core.Enums.ServiceRole.Basic.ToString(),
            ServiceRoleId = default,
            RoleInOrganisation = Core.Enums.PersonRole.Admin.ToString(),
        };

        Exception result = null;

        SetupBase(userData);

        // Act
        try
        {
            await SystemUnderTest.CheckCompaniesHouseDetails();
        }
        catch (Exception ex)
        {
            result = ex;
        }

        // Assert
        result.Should().BeOfType<InvalidOperationException>();
        SessionManagerMock.Verify(m => m.GetSessionAsync(It.IsAny<ISession>()), Times.Once);
    }

    [TestMethod]
    public async Task CompanyDetailsHaveNotChanged_ShouldThrowInvalidOperationException_WhenServiceRoleIdIsDefault()
    {
        // Arrange
        var userData = new UserData
        {
            ServiceRole = Core.Enums.ServiceRole.Basic.ToString(),
            ServiceRoleId = default,
            RoleInOrganisation = Core.Enums.PersonRole.Admin.ToString(),
        };

        Exception result = null;

        SetupBase(userData);

        // Act
        try
        {
            await SystemUnderTest.CompanyDetailsHaveNotChanged();
        }
        catch (Exception ex)
        {
            result = ex;
        }

        // Assert
        result.Should().BeOfType<InvalidOperationException>();
        Assert.AreEqual("Unknown service role.", result.Message);
        SessionManagerMock.Verify(m => m.GetSessionAsync(It.IsAny<ISession>()), Times.Never);
    }

    [TestMethod]
    public async Task CompanyDetailsHaveNotChanged_ShouldThrowInvalidOperationException_WhenRoleInOrganisationIsEmpty()
    {
        // Arrange
        var userData = new UserData
        {
            ServiceRole = Core.Enums.ServiceRole.Basic.ToString(),
            ServiceRoleId = 3,
            RoleInOrganisation = string.Empty,
        };

        Exception result = null;

        SetupBase(userData);

        // Act
        try
        {
            await SystemUnderTest.CompanyDetailsHaveNotChanged();
        }
        catch (Exception ex)
        {
            result = ex;
        }

        // Assert
        result.Should().BeOfType<InvalidOperationException>();
        Assert.AreEqual("Unknown role in organisation.", result.Message);
        SessionManagerMock.Verify(m => m.GetSessionAsync(It.IsAny<ISession>()), Times.Never);
    }

    [TestMethod]
    public async Task CompanyDetailsHaveNotChanged_ShouldThrowInvalidOperationException_WhenRoleInOrganisationIsNull()
    {
        // Arrange
        var userData = new UserData
        {
            ServiceRole = Core.Enums.ServiceRole.Basic.ToString(),
            ServiceRoleId = 3,
            RoleInOrganisation = null,
        };

        Exception result = null;

        SetupBase(userData);

        // Act
        try
        {
            await SystemUnderTest.CompanyDetailsHaveNotChanged();
        }
        catch (Exception ex)
        {
            result = ex;
        }

        // Assert
        result.Should().BeOfType<InvalidOperationException>();
        Assert.AreEqual("Unknown role in organisation.", result.Message);
        SessionManagerMock.Verify(m => m.GetSessionAsync(It.IsAny<ISession>()), Times.Never);
    }

    private UserData SetupUserData(
        string serviceRole)
    {
        var userData = new UserData
        {
            FirstName = FirstName,
            LastName = LastName,
            JobTitle = JobTitle,
            Telephone = Telephone,
            ServiceRole = serviceRole,
            ServiceRoleId = ServiceRoleId,
            RoleInOrganisation = RoleInOrganisation,

            Organisations = new List<Organisation>
            {
                new Organisation
                {
                    Id = Guid.NewGuid(),
                    Name = OrganisationName,
                    OrganisationType = OrganisationType,
                    SubBuildingName = SubBuildingName,
                    BuildingNumber = BuildingNumber,
                    BuildingName = BuildingName,
                    Street = Street,
                    Town = Town,
                    County = County,
                    Postcode = Postcode,
                }
            }
        };

        // Create a mock identity
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.UserData, JsonSerializer.Serialize(userData)),
        };

        var identity = new Mock<ClaimsIdentity>();
        identity.Setup(i => i.IsAuthenticated).Returns(true);
        identity.Setup(i => i.Claims).Returns(claims);

        // Create a mock ClaimsPrincipal
        var mockClaimsPrincipal = new Mock<ClaimsPrincipal>();
        mockClaimsPrincipal.Setup(p => p.Identity).Returns(identity.Object);
        mockClaimsPrincipal.Setup(p => p.Claims).Returns(claims);

        // Use the mock ClaimsPrincipal in your tests
        var claimsPrincipal = mockClaimsPrincipal.Object;

        HttpContextMock.Setup(c => c.User).Returns(claimsPrincipal);

        return userData;
    }

    [TestMethod]
    public async Task ChangeCompanyDetails_ReturnsViewResult()
    {
        // Arrange
        SetupBase();

        // Act
        var result = await SystemUnderTest.ChangeCompanyDetails();

        // Assert
        Assert.IsInstanceOfType(result, typeof(ViewResult));
    }

    [TestMethod]
    public async Task CheckData_RedirectsToCompanyDetailsHaveNotChanged_WhenTheDataMatches()
    {
        // Arrange
        var mockUserData = new UserData
        {
            Organisations = new List<Organisation>
            {
                new Organisation
                {
                    Name = "Org Name",
                    TradingName = "Trading Name",
                    SubBuildingName = "Sub Building",
                    BuildingName = "Building Name",
                    BuildingNumber = "1",
                    Street = "Street",
                    Locality = "Locality",
                    DependentLocality = "Dependent Locality",
                    Town = "Town",
                    County = "County",
                    Country = "Country",
                    Postcode = "Postcode",
                    CompaniesHouseNumber = "12345678"
                }
            }
        };

        var companiesHouseResponse = new CompaniesHouseResponse
        {
            Organisation = new OrganisationDto
            {
                Name = "Org Name",
                TradingName = "Trading Name",
                RegisteredOffice = new AddressDto
                {
                    SubBuildingName = "Sub Building",
                    BuildingName = "Building Name",
                    BuildingNumber = "1",
                    Street = "Street",
                    Locality = "Locality",
                    DependentLocality = "Dependent Locality",
                    Town = "Town",
                    County = "County",
                    Country = new CountryDto { Name = "Country" },
                    Postcode = "Postcode"
                }
            }
        };

        SetupBase(mockUserData);

        SessionManagerMock.Setup(sm => sm.GetSessionAsync(It.IsAny<ISession>()))
            .ReturnsAsync(new JourneySession { UserData = mockUserData });

        FacadeServiceMock.Setup(f => f.GetCompaniesHouseResponseAsync(It.IsAny<string?>()))
            .ReturnsAsync(companiesHouseResponse);

        // Act
        var result = await SystemUnderTest.CheckData() as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(nameof(AccountManagementController.CompanyDetailsHaveNotChanged), result.ActionName);

        FacadeServiceMock.Verify(f => f.GetCompaniesHouseResponseAsync(It.IsAny<string>()), Times.Once);
    }

    [TestMethod]
    public async Task CheckData_RedirectsToConfirmCompanyDetails_WhenTheDataDoesNotMatch()
    {
        // Arrange
        var mockUserData = new UserData
        {
            Organisations = new List<Organisation>
            {
                new Organisation
                {
                    Name = "Org Name",
                    TradingName = "Trading Name",
                    SubBuildingName = "Sub Building",
                    BuildingName = "Building Name",
                    BuildingNumber = "1",
                    Street = "Street",
                    Locality = "Locality",
                    DependentLocality = "Dependent Locality",
                    Town = "Town",
                    County = "County",
                    Country = "Country",
                    Postcode = "Postcode",
                    CompaniesHouseNumber = "12345678"
                }
            }
        };

        var companiesHouseResponse = new CompaniesHouseResponse
        {
            Organisation = new OrganisationDto
            {
                Name = "Different Org Name", // Simulating mismatch
                TradingName = "Trading Name",
                RegisteredOffice = new AddressDto
                {
                    SubBuildingName = "Sub Building",
                    BuildingName = "Building Name",
                    BuildingNumber = "1",
                    Street = "Street",
                    Locality = "Locality",
                    DependentLocality = "Dependent Locality",
                    Town = "Town",
                    County = "County",
                    Country = new CountryDto { Name = "Country" },
                    Postcode = "Postcode"
                }
            }
        };

        SetupBase(mockUserData);

        SessionManagerMock.Setup(sm => sm.GetSessionAsync(It.IsAny<ISession>()))
            .ReturnsAsync(new JourneySession { UserData = mockUserData });

        FacadeServiceMock.Setup(f => f.GetCompaniesHouseResponseAsync(It.IsAny<string>()))
            .ReturnsAsync(companiesHouseResponse);

        // Act
        var result = await SystemUnderTest.CheckData() as RedirectToActionResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.AreEqual(nameof(AccountManagementController.ConfirmCompanyDetails), result.ActionName);

        FacadeServiceMock.Verify(f => f.GetCompaniesHouseResponseAsync(It.IsAny<string>()), Times.Once);
    }

    [TestMethod]
    public async Task CheckData_ThrowsInvalidOperationException_WhenThereIsNoOrganisationData()
    {
        // Arrange
        var mockUserData = new UserData
        {
            Organisations = new List<Organisation>()
        };

        SessionManagerMock.Setup(sm => sm.GetSessionAsync(It.IsAny<ISession>()))
            .ReturnsAsync(new JourneySession { UserData = mockUserData });

        SetupBase(mockUserData);

        // Act & Assert
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => SystemUnderTest.CheckData());

        FacadeServiceMock.Verify(f => f.GetCompaniesHouseResponseAsync(It.IsAny<string>()), Times.Never);
    }
    [TestMethod]
    public async Task EditUserDetails_LogsError_WhenAmendedUserDetailsJsonIsInvalid()
    {
        // Arrange
       
        var userData = new UserData
        {
            ServiceRole = Core.Enums.ServiceRole.Approved.ToString(),
            ServiceRoleId = 1,
            RoleInOrganisation = PersonRole.Admin.ToString(),
        };
        SetupBase(userData);

        SystemUnderTest.TempData[AccountManagementController.AmendedUserDetailsKey] = "{ invalid json }";
        // Act
        var result = await SystemUnderTest.EditUserDetails();

        // Assert
        Assert.IsInstanceOfType(result, typeof(ViewResult));
        LoggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Deserialising NewUserDetails Failed.")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }
   
    [TestMethod]
    public async Task EditUserDetails_Deserialized_Model_Correctly_WhenEditUserDetailsViewModelJsonValid()
    {         
        // Arrange
        var userData = new UserData
        {
            ServiceRole = Core.Enums.ServiceRole.Approved.ToString(),
            ServiceRoleId = 1,
            RoleInOrganisation = PersonRole.Admin.ToString(),
        };
        SetupBase(userData);
        var amendedUserDetails = new EditUserDetailsViewModel
        {
            FirstName = "First",
            LastName = "Last",
            JobTitle = "Job",
            Telephone = "Telephone"
        };
        SystemUnderTest.TempData.Add("AmendedUserDetails", JsonSerializer.Serialize(amendedUserDetails));
        // Act
        var result = await SystemUnderTest.EditUserDetails();
        // Assert
        Assert.IsInstanceOfType(result, typeof(ViewResult));
        var viewResult = (ViewResult)result;
        var viewModelResult = (EditUserDetailsViewModel)viewResult.Model;
        Assert.AreEqual(amendedUserDetails.FirstName, viewModelResult.FirstName);
        Assert.AreEqual(amendedUserDetails.LastName, viewModelResult.LastName);
        Assert.AreEqual(amendedUserDetails.JobTitle, viewModelResult.JobTitle);
        Assert.AreEqual(amendedUserDetails.Telephone, viewModelResult.Telephone);
        // Verify the session was saved and the back link was set
        SessionManagerMock.Verify(
            m =>
                m.SaveSessionAsync(
                    It.IsAny<ISession>(),
                    It.IsAny<JourneySession>())
                , Times.Once);
    }

    [TestMethod]
    public async Task EditUserDetails_Logs_Error_WhenEditUserDetailsViewModelJsonInvalid()
    {
        // Arrange
        var userData = new UserData
        {
            ServiceRole = Core.Enums.ServiceRole.Approved.ToString(),
            ServiceRoleId = 1,
            RoleInOrganisation = PersonRole.Admin.ToString(),
        };
        SetupBase(userData);
        SystemUnderTest.TempData.Add("AmendedUserDetails", "{ invalid json }");
        // Act
        var result = await SystemUnderTest.EditUserDetails();
        // Assert
        Assert.IsInstanceOfType(result, typeof(ViewResult));
        var viewResult = (ViewResult)result;
        var viewModelResult = (EditUserDetailsViewModel)viewResult.Model;

        LoggerMock.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Deserialising NewUserDetails Failed.")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
        // Verify the session was saved and the back link was set
        SessionManagerMock.Verify(
            m =>
                m.SaveSessionAsync(
                    It.IsAny<ISession>(),
                    It.IsAny<JourneySession>())
                , Times.Once);
    }

    [TestMethod]
    public async Task ManageAccount_ShouldUseExistingSession_WhenSessionIsNotNull()
    {
        // Arrange
        var existingSession = new JourneySession();
        SessionManagerMock.Setup(sm => sm.GetSessionAsync(It.IsAny<ISession>()))
            .ReturnsAsync(existingSession);

        var model = new ManageAccountViewModel();

        // Act
        var result = await SystemUnderTest.ManageAccount(model);

        // Assert
        Assert.IsInstanceOfType(result, typeof(ViewResult));
        // Optionally, check that the session used is the one you provided
    }

    [TestMethod]
    public async Task ManageAccount_CreatesNewSession_WhenSessionIsNull()
    {
        // Arrange
        SessionManagerMock.Setup(sm => sm.GetSessionAsync(It.IsAny<ISession>()))
            .ReturnsAsync((JourneySession)null); // Simulate no session

        var model = new ManageAccountViewModel();

        // Act
        var result = await SystemUnderTest.ManageAccount(model);

        // Assert
        Assert.IsInstanceOfType(result, typeof(ViewResult));
        // Optionally, check that session is not null after the call
    }

    [TestMethod]
    public async Task ManageAccount_SetsOrganisationFieldsToNull_WhenUserOrgIsNull()
    {
        // Arrange: UserData with no organisations
        var userData = new UserData
        {
            FirstName = FirstName,
            LastName = LastName,
            JobTitle = JobTitle,
            Telephone = Telephone,
            ServiceRole = ServiceRole.Approved.ToString(),
            ServiceRoleId = ServiceRoleId,
            RoleInOrganisation = RoleInOrganisation,
            Organisations = new List<Organisation>() // Empty list
        };

        SetupBase(userData: userData);

        var session = new JourneySession
        {
            AccountManagementSession = new AccountManagementSession()
        };

        SessionManagerMock.Setup(sm => sm.GetSessionAsync(It.IsAny<ISession>()))
            .ReturnsAsync(session);

        // Act
        var result = await SystemUnderTest.ManageAccount(new ManageAccountViewModel()) as ViewResult;

        // Assert
        Assert.IsNotNull(result);
        Assert.IsNull(session.AccountManagementSession.OrganisationName);
        Assert.IsNull(session.AccountManagementSession.OrganisationType);
        Assert.IsNull(session.AccountManagementSession.BusinessAddress.Postcode);
    }

    [TestMethod]
    public async Task ConfirmDetailsOfTheCompany_Post_Redirects_To_UkNation()
    {
        // Act
        var result = await SystemUnderTest.ConfirmDetailsOfTheCompany();

        // Assert
        Assert.IsNotNull(result, "Action should return a result.");

        var redirect = result as RedirectToActionResult;
        Assert.IsNotNull(redirect, "Result should be a RedirectToActionResult.");

        const string expectedAction = "UkNation"; 
        Assert.AreEqual(expectedAction, redirect.ActionName, "Should redirect to the UkNation action.");
    }
}